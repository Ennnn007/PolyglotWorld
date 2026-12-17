# LinguaSphere (Polyglot World)

A multilingual language learning and social platform inspired by Duolingo.
Group project (3 members).

## Features
- Courses, lessons and quizzes
- Speaking practice (browser Web Speech API)
- Email verification codes
- VIP plans (demo payment flow)
- Friends, chat, calls, community and ranking
- Admin pages for users, shop, VIP and reports

## Built with
ASP.NET Core MVC (.NET 10), Entity Framework Core, SQL Server LocalDB, HTML, CSS, JavaScript

## Requirements
- Windows
- Visual Studio with .NET 10 support
- Workload: **ASP.NET and web development**
- Component: **SQL Server Express LocalDB**

## How to run
1. Click **Code > Download ZIP**, then **Extract All**.
2. Open `PolyglotWorld.sln` in Visual Studio.
3. Press **F5**. The database is created and filled with starter data automatically.
4. Log in with a test account below.

## Test accounts
| Role     | Email                  | Password     |
|----------|------------------------|--------------|
| Admin    | admin@polyglot.com     | Admin@123    |
| Educator | educator@polyglot.com  | Educator@123 |
| Learner  | learner@polyglot.com   | Learner@123  |

## Email setup (optional)
Only needed to receive verification codes, for example when registering a new account.

1. Turn on 2-Step Verification on your Gmail account and create an **App Password**.
2. Right-click the **PolyglotWorld** project > **Manage User Secrets**.
3. Add this and save:

```json
{
  "Email": {
    "User": "your-email@gmail.com",
    "From": "your-email@gmail.com",
    "Password": "your-16-character-app-password"
  }
}
```

4. Run the app again.

## Notes
- For speaking practice, use Chrome or Edge and allow microphone access.
- If there is a database error, check that SQL Server Express LocalDB is installed.
