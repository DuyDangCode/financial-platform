using System.Globalization;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FinancialPlatform.Infrastructure.Caching;

/// <summary>
/// Zero-dependency RESP2 Redis client with strict timeouts and a fail-open circuit breaker.
/// </summary>
public sealed class RedisCacheStore : ICacheStore, IDisposable
{
    private readonly string _host;
    private readonly int _port;
    private readonly string? _password;
    private readonly int _database;
    private readonly CacheOptions _options;
    private readonly ILogger<RedisCacheStore> _logger;
    private readonly SemaphoreSlim _mutex = new(1, 1);

    private TcpClient? _client;
    private BufferedStream? _stream;
    private DateTimeOffset _circuitOpenUntilUtc = DateTimeOffset.MinValue;
    private bool _disposed;

    public RedisCacheStore(
        string connectionString,
        IOptions<CacheOptions> options,
        ILogger<RedisCacheStore> logger)
    {
        (_host, _port, _password, _database) = ParseConnectionString(connectionString);
        _options = options.Value;
        _logger = logger;
    }

    public async Task<string?> GetStringAsync(string key, CancellationToken cancellationToken = default)
    {
        var result = await ExecuteFailOpenAsync(
            ct => SendCommandAsync(ct, "GET", key),
            defaultValue: (string?)null,
            cancellationToken);
        return result;
    }

    public Task SetStringAsync(string key, string value, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        if (ttl <= TimeSpan.Zero)
        {
            return Task.CompletedTask;
        }

        var ttlMs = Math.Max(1L, (long)ttl.TotalMilliseconds).ToString(CultureInfo.InvariantCulture);
        return ExecuteFailOpenAsync(
            ct => SendCommandAsync(ct, "SET", key, value, "PX", ttlMs),
            defaultValue: (string?)null,
            cancellationToken);
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
        => ExecuteFailOpenAsync(
            ct => SendCommandAsync(ct, "DEL", key),
            defaultValue: (string?)null,
            cancellationToken);

    public Task RemoveManyAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default)
    {
        var keyList = keys.Where(k => !string.IsNullOrEmpty(k)).Distinct().ToArray();
        if (keyList.Length == 0)
        {
            return Task.CompletedTask;
        }

        var args = new string[keyList.Length + 1];
        args[0] = "DEL";
        Array.Copy(keyList, 0, args, 1, keyList.Length);

        return ExecuteFailOpenAsync(
            ct => SendCommandAsync(ct, args),
            defaultValue: (string?)null,
            cancellationToken);
    }

    public async Task<bool> PingAsync(CancellationToken cancellationToken = default)
    {
        var response = await ExecuteFailOpenAsync(
            ct => SendCommandAsync(ct, "PING"),
            defaultValue: (string?)null,
            cancellationToken);
        return string.Equals(response, "PONG", StringComparison.OrdinalIgnoreCase);
    }

    private async Task<T> ExecuteFailOpenAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        T defaultValue,
        CancellationToken cancellationToken)
    {
        if (_disposed || DateTimeOffset.UtcNow < _circuitOpenUntilUtc)
        {
            return defaultValue;
        }

        await _mutex.WaitAsync(cancellationToken);
        try
        {
            if (_disposed || DateTimeOffset.UtcNow < _circuitOpenUntilUtc)
            {
                return defaultValue;
            }

            using var opCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            opCts.CancelAfter(Math.Max(50, _options.RedisOperationTimeoutMs));

            return await operation(opCts.Token);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            ResetConnection();
            var cooldown = Math.Max(1, _options.RedisCircuitBreakerSeconds);
            _circuitOpenUntilUtc = DateTimeOffset.UtcNow.AddSeconds(cooldown);
            _logger.LogWarning(
                ex,
                "Redis unavailable at {Host}:{Port}; opening fail-open circuit breaker for {CooldownSeconds}s.",
                _host,
                _port,
                cooldown);
            return defaultValue;
        }
        finally
        {
            _mutex.Release();
        }
    }

    private async Task<string?> SendCommandAsync(CancellationToken cancellationToken, params string[] args)
    {
        await EnsureConnectedAsync(cancellationToken);
        var stream = _stream!;

        var payload = BuildRespCommand(args);
        await stream.WriteAsync(payload, cancellationToken);
        await stream.FlushAsync(cancellationToken);

        return await ReadRespReplyAsync(stream, cancellationToken);
    }

    private async Task EnsureConnectedAsync(CancellationToken cancellationToken)
    {
        if (_client is { Connected: true } && _stream is not null)
        {
            return;
        }

        ResetConnection();

        var client = new TcpClient();
        using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        connectCts.CancelAfter(Math.Max(50, _options.RedisConnectTimeoutMs));

        await client.ConnectAsync(_host, _port, connectCts.Token);
        var stream = new BufferedStream(client.GetStream(), 8192);

        _client = client;
        _stream = stream;

        if (!string.IsNullOrEmpty(_password))
        {
            await stream.WriteAsync(BuildRespCommand("AUTH", _password), cancellationToken);
            await stream.FlushAsync(cancellationToken);
            await ReadRespReplyAsync(stream, cancellationToken);
        }

        if (_database > 0)
        {
            await stream.WriteAsync(
                BuildRespCommand("SELECT", _database.ToString(CultureInfo.InvariantCulture)),
                cancellationToken);
            await stream.FlushAsync(cancellationToken);
            await ReadRespReplyAsync(stream, cancellationToken);
        }
    }

    private static byte[] BuildRespCommand(params string[] args)
    {
        using var ms = new MemoryStream();
        var header = Encoding.ASCII.GetBytes($"*{args.Length}\r\n");
        ms.Write(header);

        foreach (var arg in args)
        {
            var bytes = Encoding.UTF8.GetBytes(arg);
            var prefix = Encoding.ASCII.GetBytes($"${bytes.Length}\r\n");
            ms.Write(prefix);
            ms.Write(bytes);
            ms.Write("\r\n"u8);
        }

        return ms.ToArray();
    }

    private static async Task<string?> ReadRespReplyAsync(Stream stream, CancellationToken cancellationToken)
    {
        var line = await ReadLineAsync(stream, cancellationToken);
        if (string.IsNullOrEmpty(line))
        {
            throw new IOException("Unexpected EOF from Redis.");
        }

        var prefix = line[0];
        var body = line[1..];

        return prefix switch
        {
            '+' => body,
            ':' => body,
            '-' => throw new InvalidOperationException($"Redis error: {body}"),
            '$' => await ReadBulkStringAsync(stream, int.Parse(body, CultureInfo.InvariantCulture), cancellationToken),
            '*' => await ReadArrayAndReturnLastAsync(stream, int.Parse(body, CultureInfo.InvariantCulture), cancellationToken),
            _ => throw new InvalidDataException($"Unsupported RESP2 prefix '{prefix}'.")
        };
    }

    private static async Task<string?> ReadBulkStringAsync(Stream stream, int length, CancellationToken cancellationToken)
    {
        if (length < 0)
        {
            return null;
        }

        var buffer = new byte[length];
        var offset = 0;
        while (offset < length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(offset, length - offset), cancellationToken);
            if (read == 0)
            {
                throw new IOException("Unexpected EOF while reading Redis bulk string.");
            }
            offset += read;
        }

        // Consume trailing \r\n
        var crlf = new byte[2];
        var crlfRead = 0;
        while (crlfRead < 2)
        {
            var read = await stream.ReadAsync(crlf.AsMemory(crlfRead, 2 - crlfRead), cancellationToken);
            if (read == 0)
            {
                throw new IOException("Unexpected EOF after Redis bulk string.");
            }
            crlfRead += read;
        }

        return Encoding.UTF8.GetString(buffer);
    }

    private static async Task<string?> ReadArrayAndReturnLastAsync(Stream stream, int count, CancellationToken cancellationToken)
    {
        if (count < 0)
        {
            return null;
        }

        string? last = null;
        for (var i = 0; i < count; i++)
        {
            last = await ReadRespReplyAsync(stream, cancellationToken);
        }

        return last;
    }

    private static async Task<string> ReadLineAsync(Stream stream, CancellationToken cancellationToken)
    {
        var bytes = new List<byte>(64);
        var single = new byte[1];

        while (true)
        {
            var read = await stream.ReadAsync(single.AsMemory(0, 1), cancellationToken);
            if (read == 0)
            {
                throw new IOException("Redis connection closed.");
            }

            var b = single[0];
            if (b == '\n')
            {
                if (bytes.Count > 0 && bytes[^1] == '\r')
                {
                    bytes.RemoveAt(bytes.Count - 1);
                }

                return Encoding.UTF8.GetString(bytes.ToArray());
            }

            bytes.Add(b);
        }
    }

    private void ResetConnection()
    {
        try { _stream?.Dispose(); } catch { /* ignore */ }
        try { _client?.Dispose(); } catch { /* ignore */ }
        _stream = null;
        _client = null;
    }

    internal static (string Host, int Port, string? Password, int Database) ParseConnectionString(string connectionString)
    {
        var trimmed = connectionString.Trim();
        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) &&
            (uri.Scheme.Equals("redis", StringComparison.OrdinalIgnoreCase) ||
             uri.Scheme.Equals("rediss", StringComparison.OrdinalIgnoreCase)))
        {
            var host = string.IsNullOrWhiteSpace(uri.Host) ? "localhost" : uri.Host;
            var port = uri.Port > 0 ? uri.Port : 6379;
            string? password = null;
            if (!string.IsNullOrEmpty(uri.UserInfo))
            {
                var colonIdx = uri.UserInfo.IndexOf(':');
                password = colonIdx >= 0 ? uri.UserInfo[(colonIdx + 1)..] : uri.UserInfo;
            }

            var db = 0;
            var path = uri.AbsolutePath.Trim('/');
            if (int.TryParse(path, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedDb))
            {
                db = parsedDb;
            }

            return (host, port, password, db);
        }

        var parts = trimmed.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var hostPort = parts[0];
        var lastColon = hostPort.LastIndexOf(':');
        var parsedHost = lastColon > 0 ? hostPort[..lastColon] : hostPort;
        var parsedPort = lastColon > 0 && int.TryParse(hostPort[(lastColon + 1)..], out var p) ? p : 6379;

        string? pwd = null;
        var database = 0;
        for (var i = 1; i < parts.Length; i++)
        {
            var kv = parts[i].Split('=', 2);
            if (kv.Length != 2) continue;

            if (kv[0].Equals("password", StringComparison.OrdinalIgnoreCase))
            {
                pwd = kv[1];
            }
            else if (kv[0].Equals("defaultDatabase", StringComparison.OrdinalIgnoreCase) &&
                     int.TryParse(kv[1], out var d))
            {
                database = d;
            }
        }

        return (parsedHost, parsedPort, pwd, database);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        ResetConnection();
        _mutex.Dispose();
    }
}
