# ZomatoFoodDeliverySystem

A full-featured food delivery backend system inspired by Zomato, built with .NET 10.0 and following a clean, layered architecture.

## Table of Contents

- [Overview](#overview)
- [Features](#features)
- [Project Structure](#project-structure)
- [Application Flow](#application-flow)
- [API Endpoints](#api-endpoints)
- [Getting Started](#getting-started)
- [Contributing](#contributing)
- [License](#license)

---

## Overview

ZomatoFoodDeliverySystem is a scalable backend solution for a food delivery platform. It manages restaurants, menus, orders, carts, user authentication, addresses, and reviews. The project is organized using Domain-Driven Design (DDD) principles and a layered architecture for maintainability and testability.

## Features

- User authentication (JWT-based)
- Restaurant and menu management
- Cart and order management
- Address management
- Review and rating system
- Clean separation of concerns (API, Application, Domain, Infrastructure)
- Entity Framework Core for data access
- Validation and error handling

## Project Structure

```
ZomatoFoodOrderApp_3/
│
├── Zomato.Api/             # ASP.NET Core Web API (entry point)
│   ├── Controllers/        # API controllers for all resources
│   ├── appsettings.json    # Configuration files
│   └── ...
│
├── Zomato.Application/     # Application layer (business logic, services)
│   ├── Addresses/
│   ├── Auth/
│   ├── Cart/
│   ├── Menu/
│   ├── Orders/
│   ├── Restaurants/
│   ├── Reviews/
│   └── ...
│
├── Zomato.Domain/          # Domain layer (entities, core models)
│   ├── Entities/
│   └── ...
│
├── Zomato.Infrastructure/  # Infrastructure layer (data access, repositories)
│   ├── Persistence/
│   ├── Repositories/
│   └── ...
│
└── README.md               # Project documentation
```

## Application Flow

1. **API Layer (Zomato.Api):**
   - Receives HTTP requests via controllers (e.g., `OrdersController`, `AuthController`).
   - Validates input and delegates to the Application layer.

2. **Application Layer (Zomato.Application):**
   - Contains business logic and service classes (e.g., `OrderService`, `AuthService`).
   - Coordinates domain entities and repositories.

3. **Domain Layer (Zomato.Domain):**
   - Defines core entities and business rules (e.g., `User`, `Order`, `Restaurant`).

4. **Infrastructure Layer (Zomato.Infrastructure):**
   - Implements data persistence (Entity Framework Core DbContext, repositories).
   - Handles migrations and database access.

**Typical Request Flow:**
```
Client → API Controller → Application Service → Domain Entity/Repository → Database
```

## API Endpoints (High-Level)

- **Authentication:** `/api/auth` (login, register)
- **Restaurants:** `/api/restaurants` (list, details, create, update)
- **Menu:** `/api/menu` (list, add, update menu items)
- **Cart:** `/api/cart` (add/remove items, view cart)
- **Orders:** `/api/orders` (place order, order history)
- **Addresses:** `/api/addresses` (add, update, delete addresses)
- **Reviews:** `/api/reviews` (add, view, update reviews)

> For detailed request/response formats, see the respective controller files in `Zomato.Api/Controllers/`.

## Getting Started

### Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download)
- SQL Server or compatible database (if using EF Core with SQL Server)

### Setup

1. **Clone the repository:**
   ```bash
   git clone https://github.com/saylrane/ZomatoFoodDeliverySystem.git
   cd ZomatoFoodDeliverySystem
   ```

2. **Restore dependencies:**
   ```bash
   dotnet restore
   ```

3. **Apply migrations and update the database:**
   ```bash
   cd Zomato.Api
   dotnet ef database update
   ```

4. **Run the API:**
   ```bash
   dotnet run
   ```

5. **Access the API:**
   - By default, the API runs at `https://localhost:5001` or `http://localhost:5000`.

## Contributing

Contributions are welcome! Please fork the repository and submit a pull request.

## License

This project is licensed under the MIT License.
