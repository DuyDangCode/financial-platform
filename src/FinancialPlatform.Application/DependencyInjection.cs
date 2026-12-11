using FinancialPlatform.Application.Features.Account.Commands.CreatePortfolio;
using FinancialPlatform.Application.Features.Account.Commands.UpdatePortfolio;
using FinancialPlatform.Application.Features.Account.Commands.UpdatePortfolioStatus;
using FinancialPlatform.Application.Features.Account.Queries.GetPortfolioDetail;
using FinancialPlatform.Application.Features.Account.Queries.GetPortfolioPerformance;
using FinancialPlatform.Application.Features.Account.Queries.ListPortfolioPositions;
using FinancialPlatform.Application.Features.Account.Queries.ListPortfolios;
using FinancialPlatform.Application.Features.Assets.Commands.CreateAsset;
using FinancialPlatform.Application.Features.Assets.Commands.RefreshAssetPrice;
using FinancialPlatform.Application.Features.Assets.Commands.UpdateAssetStatus;
using FinancialPlatform.Application.Features.Assets.Queries.GetAssetBySymbol;
using FinancialPlatform.Application.Features.Assets.Queries.ListAssets;
using FinancialPlatform.Application.Features.Authentication.Commands.ChangePassword;
using FinancialPlatform.Application.Features.Authentication.Commands.ForgotPassword;
using FinancialPlatform.Application.Features.Authentication.Commands.Login;
using FinancialPlatform.Application.Features.Authentication.Commands.Logout;
using FinancialPlatform.Application.Features.Authentication.Commands.Refresh;
using FinancialPlatform.Application.Features.Authentication.Commands.Register;
using FinancialPlatform.Application.Features.Authentication.Commands.ResetPassword;
using FinancialPlatform.Application.Features.Dashboard.Queries.GetInvestorDashboard;
using FinancialPlatform.Application.Features.Permissions.Queries.GetCurrentUserPermissions;
using FinancialPlatform.Application.Features.Permissions.Queries.GetPermissionMatrix;
using FinancialPlatform.Application.Features.Roles.Commands.AssignRole;
using FinancialPlatform.Application.Features.Roles.Commands.CreateRole;
using FinancialPlatform.Application.Features.Roles.Commands.RevokeRole;
using FinancialPlatform.Application.Features.Roles.Queries.ListRoles;
using FinancialPlatform.Application.Features.Users.Commands.UpdateCurrentUserProfile;
using FinancialPlatform.Application.Features.Users.Commands.UpdateUserStatus;
using FinancialPlatform.Application.Features.Users.Queries.GetCurrentUserActivity;
using FinancialPlatform.Application.Features.Users.Queries.GetCurrentUserProfile;
using FinancialPlatform.Application.Features.Users.Queries.ListUsers;
using FinancialPlatform.Application.Features.Orders.Commands.CancelOrder;
using FinancialPlatform.Application.Features.Orders.Commands.ExecuteOrder;
using FinancialPlatform.Application.Features.Orders.Commands.PlaceOrder;
using FinancialPlatform.Application.Features.Orders.Queries.GetOrderDetail;
using FinancialPlatform.Application.Features.Orders.Queries.ListOrders;
using FinancialPlatform.Application.Features.Transactions.Queries.GetTransactionDetail;
using FinancialPlatform.Application.Features.Transactions.Queries.ListTransactions;
using Microsoft.Extensions.DependencyInjection;

namespace FinancialPlatform.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<LoginCommandHandler>();
        services.AddScoped<RegisterCommandHandler>();
        services.AddScoped<RefreshCommandHandler>();
        services.AddScoped<LogoutCommandHandler>();
        services.AddScoped<ChangePasswordCommandHandler>();
        services.AddScoped<ForgotPasswordCommandHandler>();
        services.AddScoped<ResetPasswordCommandHandler>();

        // Account / Portfolio
        services.AddScoped<CreatePortfolioCommandHandler>();
        services.AddScoped<UpdatePortfolioCommandHandler>();
        services.AddScoped<UpdatePortfolioStatusCommandHandler>();
        services.AddScoped<ListPortfoliosQueryHandler>();
        services.AddScoped<GetPortfolioDetailQueryHandler>();
        services.AddScoped<ListPortfolioPositionsQueryHandler>();
        services.AddScoped<GetPortfolioPerformanceQueryHandler>();

        // Assets
        services.AddScoped<ListAssetsQueryHandler>();
        services.AddScoped<GetAssetBySymbolQueryHandler>();
        services.AddScoped<CreateAssetCommandHandler>();
        services.AddScoped<RefreshAssetPriceCommandHandler>();
        services.AddScoped<UpdateAssetStatusCommandHandler>();

        // Orders
        services.AddScoped<PlaceOrderCommandHandler>();
        services.AddScoped<ExecuteOrderCommandHandler>();
        services.AddScoped<CancelOrderCommandHandler>();
        services.AddScoped<GetOrderDetailQueryHandler>();
        services.AddScoped<ListOrdersQueryHandler>();

        // Transactions
        services.AddScoped<ListTransactionsQueryHandler>();
        services.AddScoped<GetTransactionDetailQueryHandler>();

        // Dashboard
        services.AddScoped<GetInvestorDashboardQueryHandler>();

        // Users
        services.AddScoped<GetCurrentUserProfileQueryHandler>();
        services.AddScoped<UpdateCurrentUserProfileCommandHandler>();
        services.AddScoped<GetCurrentUserActivityQueryHandler>();
        services.AddScoped<ListUsersQueryHandler>();
        services.AddScoped<UpdateUserStatusCommandHandler>();

        // Roles
        services.AddScoped<ListRolesQueryHandler>();
        services.AddScoped<CreateRoleCommandHandler>();
        services.AddScoped<AssignRoleCommandHandler>();
        services.AddScoped<RevokeRoleCommandHandler>();

        // Permissions
        services.AddScoped<GetCurrentUserPermissionsQueryHandler>();
        services.AddScoped<GetPermissionMatrixQueryHandler>();

        return services;
    }
}
