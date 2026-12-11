# Frontend Pages

| Route | Page / Purpose | Design Doc | Status |
| --- | --- | --- | --- |
| `/` | Home / marketing landing with auth CTAs | [home.md](./home.md) | Implemented |
| `/login` | Login screen (`POST /api/auth/login`) | [login.md](./login.md) | Implemented |
| `/register` | Registration screen (`POST /api/auth/register`) | [register.md](./register.md) | Implemented |
| `/dashboard` | Investor portfolio overview & KPI summary (`GET /api/dashboard/overview`) | [dashboard.md](./dashboard.md) | Implemented |
| `/portfolios` | Portfolio CRUD & positions breakdown (`api/account`) | [portfolios.md](./portfolios.md) | Implemented |
| `/trading` | Asset lookup, order entry, execution & order history (`api/asset`, `api/order`) | [trading.md](./trading.md) | Implemented |
| `/transactions` | Immutable financial transaction history (`api/transaction`) | [transactions.md](./transactions.md) | Implemented |

Statuses: Planned → Designed (spec exists) → Implemented (code + lint green).
