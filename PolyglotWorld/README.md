# LinguaSphere

A multilingual language learning website, inspired by Duolingo.

## Features
- Courses, lessons and quizzes
- Speaking practice using the browser's Web Speech API
- Email verification codes
- VIP plans (demo payment flow)
- Friends, chat, calls, community and ranking
- Admin pages for users, shop, VIP and reports

## Built with
ASP.NET Core MVC (C#), SQL Server LocalDB, HTML, CSS, JavaScript


Multilingual learning & social platform. ASP.NET Core MVC (.NET 10) + SQL Server Express + EF Core.

## Run it
1. Open `PolyglotWorld.sln` in Visual Studio.
2. Press **F5**. The database `PolyglotWorldDb` is created and seeded automatically.
3. If your SQL Server is not `.\SQLEXPRESS`, change the connection string in `PolyglotWorld/appsettings.json`.

## Test accounts
| Role | Email | Password |
|------|-------|----------|
| Admin | admin@polyglot.com | Admin@123 |
| Educator | educator@polyglot.com | Educator@123 |
| Learner | learner@polyglot.com | Learner@123 |

## Folder guide
- `Models/` database tables
- `Data/` DbContext + seed data
- `Controllers/` request handling
- `ViewModels/` form models with validation
- `Views/` HTML pages
- `Services/` helper classes (password hashing, ...)

## Note
`EnsureCreated()` builds the tables the first time only. If you change a Model later, delete the database in SQL Server Object Explorer and run again (until we switch to migrations).
