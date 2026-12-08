# CookBookApp

> A simple web application for keeping all your recipes organized in one place

![.NET Version](https://img.shields.io/badge/.NET-10.0-purple)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-10.0-blue)
![EF Core](https://img.shields.io/badge/EF%20Core-10.0-512BD4?)
![License](https://img.shields.io/badge/license-MIT-green)

## Table of Contents
- [About the Project](#about)
- [Technologies Used](#technologies)
- [Prerequisites](#prerequisites)
- [Project Structure](#project-structure)
- [Features](#features)
- [Database Setup](#database-setup)
- [Usage](#usage)
- [Tests](#testscoverage)
- [License](#license)

## About
This is a simple web application for keeping all your recipes organized in one place. The problem is solve is instead of searching through scattered notes and loose sheets of paper, you can store your recipes digitally and find what you need in seconds. It is built for anyone who wants a clean, centralized personal cookbook.

## Technologies

| Technology            | Version   | Purpose                          |
|-----------------------|---------- |----------------------------------|
| ASP.NET Core MVC      | 10.0      | Web framework                    |
| Entity Framework Core | 10.0      | ORM / Database access            |
| SQL Server            | -         | Database                         |
| Bootstrap             | 5.3       | Frontend styling                 |
| Razor Pages / Views   | -         | Server-side HTML rendering       |

## Prerequisites

Make sure you have the following installed before running the project:

- [.NET SDK 10.0](https://builds.dotnet.microsoft.com/dotnet/Sdk/10.0.402/dotnet-sdk-10.0.402-win-x64.exe)
- [Visual Studio 2026](https://visualstudio.microsoft.com/) or [VS Code](https://code.visualstudio.com/)
- [SQL Server](https://www.microsoft.com/en-us/sql-server)
- [Git](https://git-scm.com/) or [GitHubDesktop](https://desktop.github.com/download/)

### 1. Clone the repository

```bash
git clone https://github.com/vladimirbojinov/ASP-SoftUni-Exam.git
cd ASP-SoftUni-Exam
```

### 2. Restore dependencies

```bash
dotnet restore
```

### 3. Apply database migrations

```bash
dotnet ef database update
```

### 4. Run the application

```bash
dotnet run
```

The app will be available at `https://localhost:7065` or `http://localhost:5151`.

### Admin account
```json
"AdminUser": {
  "Email": "admin@cookbook.com",
  "Password": "Admin@1234"
},
```

---

## Project Structure

```
CookBookApp/
│
├── CookBookApp.Web/                    # ASP.NET Core MVC Web layer (entry point)
│   ├── Areas/                          # Admin panel & ASP.NET Core Identity areas
│   ├── Controllers/                    # MVC Controllers (Home, Recipe, ShoppingList)
│   ├── Extensions/                     # DI & middleware extension methods
│   ├── ViewModels/                     # Web-specific ViewModels (ErrorViewModel)
│   ├── Views/                          # Razor Views (.cshtml) & shared layouts
│   ├── wwwroot/                        # Static files (CSS, JS, favicon)
│   ├── appsettings.json                # App configuration & connection strings
│   └── Program.cs                      # App entry point & middleware setup
│
├── CookBookApp.Core/                   # Business logic / service layer
│   ├── Contracts/                      # Service interfaces (IRecipeService, etc.)
│   └── Services/                       # Service implementations (6 core services)
│
├── CookBookApp.Data/                   # Data access layer (EF Core)
│   ├── Configurations/                 # Fluent API entity configurations
│   ├── Migrations/                     # EF Core database migrations & snapshot
│   ├── Repository/                     # Generic & entity-specific repositories
│   ├── Seeding/                        # Identity roles & default user seeding
│   └── CookBookDbContext.cs            # Application DbContext
│
├── CookBookApp.DTOs/                   # Data Transfer Objects & form models
│   ├── Category/                       # Category CRUD & dropdown DTOs
│   ├── Common/                         # Shared DTOs
│   ├── Ingredient/                     # Ingredient CRUD, input & detail DTOs
│   ├── Recipe/                         # Recipe index, details & CRUD DTOs
│   ├── ShoppingList/                   # Shopping list DTOs
│   └── User/                           # User management DTOs
│
├── CookBookApp.GCommon/                # Shared cross-cutting utilities
│   ├── Common/                         # ModelResponse & PaginationResult helpers
│   ├── Constants/                      # Validation rules, roles & app constants
│   └── Enums/                          # MeasurementUnit & ResponseStatus enums
│
├── CookBookApp.Models/                 # Domain entities (Recipe, Ingredient, Category, etc.)
├── CookBookApp.Tests/                  # NUnit unit tests for the service layer
├── Directory.Build.props               # Shared MSBuild project properties
└── CookBookApp.slnx                    # Solution file
```

## Features

### App Features
- **Authentication & Personal Ownership:** Registration and login, ensuring users can only view, edit, and delete their own recipes and shopping lists.
- **Recipe Management (CRUD):** Create, view, edit, and delete recipes with prep time, cook time, servings, images, categories, and step-by-step instructions.
- **Recipe Ingredients:** Add and remove ingredients on each recipe with quantities, measurement units, and optional notes.
- **Personal Shopping List:** Build and manage a personal shopping list tied to your account.

### Admin Area
- **Category & Ingredient Management:** Full CRUD operations for managing shared recipe categories and ingredients.
- **User Management & Roles:** You can promote each user to Admin or demote him.

## Database Setup
Go in CookBookApp.Web/appsettings.json and you can edit the DefaultConnection of the database

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=.;Database=(Datebase);Integrated Security=True;TrustServerCertificate=True;"
}
```

To create and seed the database:

```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

---

## Usage

### Managing Recipes
1. **Sign In:** Register a new account or log in to access your personal cookbook.
2. **Create a Recipe:** Navigate to `/Recipe/Create` to add a new recipe with its details, category, and instructions.
3. **Add or Remove Ingredients:** Open your newly created recipe on the **Edit** page to add ingredients (with quantities, units, and optional notes) or remove existing ones.
4. **View Recipe Details:** Open the **Details** page to see the full recipe along with its ingredients and total cooking time.
5. **Delete a Recipe:** Remove a recipe at any time from either the **Index** or **Edit** page.

### Shopping List & Admin
1. **Add to shopping list** Navigate to a recipe click details and above the ingredients you can click to add to shopping list
2. **Shopping List:** Navigate to `/ShoppingList` to manage your personal shopping list.

### Admin Panel
1. Log in with an Admin account to manage **Categories**, **Ingredients**, and **Users**.

## TestsCoverage

![alt text](image.png)

## License

This project is licensed under the **MIT License**. See the [LICENSE](LICENSE) file for details.

*Built as part of the **ASP.NET Fundamentals** course.*


