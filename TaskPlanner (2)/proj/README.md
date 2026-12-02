# Personal Task Planner (C# Windows Forms, .NET 8, SQLite)

Modern UI: split-screen login with illustration, dark sidebar, dashboard cards, colored priority/status badges, icon buttons and a bar chart. All images are embedded from the `Assets` folder.

## Run
1. Install .NET 8 SDK and Visual Studio 2022 (".NET desktop development" workload).
2. Open the folder, or `TaskPlanner.csproj`, in Visual Studio. NuGet restores `Microsoft.Data.Sqlite` automatically.
3. Press F5. `planner.db` is created next to the .exe on first run.

## Default accounts
| Username | Password  | Role  |
|----------|-----------|-------|
| admin    | Admin@123 | Admin |
| staff    | Staff@123 | Staff |

## Roles
- **Staff**: sees and manages only their own tasks.
- **Admin**: sees and manages all tasks, plus Manage Users (add/delete users).

## Requirements checklist
| Requirement | Where |
|---|---|
| Login / logout | LoginForm.cs, MainForm.Logout, Program.cs loop |
| Two roles | Users.Role, Session.IsAdmin, UsersForm |
| Add / update / delete / view | MainForm + TaskEditForm + TaskRepository |
| Search and filtering | MainForm filter bar -> TaskRepository.Search |
| Validation + clear errors | TaskEditForm (ErrorProvider), UsersForm, LoginForm |
| SQLite database | Database.cs |
| DataGridView | MainForm, ReportForm, UsersForm |
| Confirmation messages | delete, complete, logout, exit, success messages |
| Exception handling | try/catch around every DB and file operation |
| Summary report | ReportForm (totals + per-category table) |
| Optional | Password hashing (PBKDF2), dashboard stat cards, bar chart, CSV export |

## Files
- `Theme.cs`: colors, fonts, icon loader, grid styling
- `Controls.cs`: RoundedButton, InputBox, CardPanel, StatCard, BarChart, etc.
- `Assets/`: logo, hero illustration, icons (PNG) and app.ico

## Change the look
Edit the colors at the top of `Theme.cs` (e.g. `Primary`) to re-theme the whole app.

## Ideas for extra marks
Dark mode, database backup (File.Copy of planner.db).
