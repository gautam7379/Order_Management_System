# Mini Order Management System

A microservices-based order management application built with **C# / ASP.NET Core (.NET 10)**. It is made of three independently deployable REST services (Customer, Product, Order) placed behind a single **YARP API Gateway**. Each service is containerised with Docker and ships with basic Kubernetes manifests.

This project is the capstone for the .NET training programme (Assignment 1).

---

## Table of Contents

1. [Project Overview](#1-project-overview)
2. [Architecture](#2-architecture)
3. [Technology Stack](#3-technology-stack)
4. [Repository Structure](#4-repository-structure)
5. [Prerequisites](#5-prerequisites)
6. [Service Ports](#6-service-ports)
7. [Database Setup](#7-database-setup)
8. [Build Instructions](#8-build-instructions)
9. [Run Instructions](#9-run-instructions)
10. [Test Instructions](#10-test-instructions)
11. [API Endpoint Summary](#11-api-endpoint-summary)
12. [API Gateway](#12-api-gateway)
13. [Docker Instructions](#13-docker-instructions)
14. [Kubernetes Instructions](#14-kubernetes-instructions)
15. [NuGet Packages](#15-nuget-packages)
16. [Git Workflow](#16-git-workflow)
17. [Known Limitations and Assumptions](#17-known-limitations-and-assumptions)

---

## 1. Project Overview

| Service | Responsibility | Database |
|---|---|---|
| **Customer Service** | Create, read, update, delete and search customers | `CustomerDb` |
| **Product Service** | Manage products and inventory (stock) | `ProductDB` |
| **Order Service** | Place, view, update and cancel orders | `orderdb` |
| **API Gateway** | Single entry point that routes requests to the services | none |

Design principles:

- Each service owns its own data and database (database-per-service).
- Each service follows a layered structure: **Controller → Service → Repository → EF Core → SQL Server**.
- Dependency injection is used throughout (interfaces for services and repositories).
- Every service exposes Swagger / OpenAPI documentation in the Development environment.
- Consumers talk to the gateway and do not need to know the internal service addresses.

---

## 2. Architecture

```text
                    Client / Swagger / Postman
                               |
                               v
                  +------------------------+
                  |       API Gateway      |   (YARP reverse proxy)
                  |   /gateway/customers   |
                  |   /gateway/products    |
                  |   /gateway/orders      |
                  +-----------+------------+
                              |
          +-------------------+-------------------+
          |                   |                   |
          v                   v                   v
  +---------------+   +---------------+   +---------------+
  |   Customer    |   |    Product    |   |     Order     |
  |   Service     |   |    Service    |   |    Service    |
  +-------+-------+   +-------+-------+   +-------+-------+
          |                   |                   |
          v                   v                   v
     CustomerDb           ProductDB             orderdb
```

Layering inside each service:

```text
Controller        -> HTTP concerns, status codes
   |
Service           -> business logic
   |
Repository        -> data access (EF Core)
   |
SQL Server
```

Development path of the project:

```text
Requirement -> C# / ASP.NET Core -> SQL Persistence -> Swagger -> Git/GitHub
   -> dotnet build/test -> Docker Image -> Container -> Kubernetes -> API Gateway
```

---

## 3. Technology Stack

- C# and ASP.NET Core Web API on **.NET 10**
- Entity Framework Core 10 with **Microsoft SQL Server**
- Swagger / OpenAPI (Swashbuckle)
- **YARP** (Yarp.ReverseProxy) as the API Gateway
- Docker
- Kubernetes (Docker Desktop Kubernetes for local use)
- Git and GitHub

---

## 4. Repository Structure

```text
Order_Management_System/
├── Order_Management_System.slnx        # Solution file
├── README.md                           # This file
│
├── ApiGateway/                         # YARP API Gateway
│   ├── Program.cs
│   ├── appsettings.json                # Routes and clusters
│   ├── ApiGateway.csproj
│   └── Dockerfile
│
├── CustomerService/
│   ├── Controllers/                    # CustomerController
│   ├── Services/                       # ICustomerService, CustomerService
│   ├── Repositories/                   # ICustomerRepository, CustomerRepository
│   ├── Data/                           # CustomerDbContext
│   ├── Models/                         # Customer
│   ├── Migrations/                     # EF Core migrations
│   ├── k8s/                            # deployment.yaml, service.yaml
│   ├── Dockerfile
│   └── CustomerService.csproj
│
├── Product_Service/
│   ├── Controllers/                    # ProductsController
│   ├── Services/                       # IProductService, ProductService
│   ├── Repositories/                   # IProductRepository, ProductRepository
│   ├── Data/                           # ProductDbContext
│   ├── Models/                         # Product
│   ├── Migrations/
│   ├── k8s/                            # product-service-deployment.yaml, product-service-service.yaml
│   ├── Dockerfile
│   ├── README.md                       # Detailed Product Service documentation
│   └── Product_Service.csproj
│
└── OrderService/
    ├── Controllers/                    # OrdersController
    ├── Services/                       # IOrderService, OrderService
    ├── Repositories/                   # IOrderRepository, OrderRepository
    ├── Clients/                        # CustomerServiceClient, ProductServiceClient
    ├── Data/                           # OrderDbContext
    ├── Models/                         # Order, OrderItem
    ├── DTOs/                           # CreateOrderDto, OrderItemDto, UpdateOrderStatusDto
    ├── Migrations/
    ├── k8s/                            # orderservice.yaml, sqlserver.yaml
    ├── Dockerfile
    └── OrderService.csproj
```

---

## 5. Prerequisites

| Tool | Purpose |
|---|---|
| [.NET 10 SDK](https://dotnet.microsoft.com/download) | Build and run the services |
| SQL Server (LocalDB, a local instance, or a Docker container) | Persistence |
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) | Containers |
| Kubernetes (enable in Docker Desktop) and `kubectl` | Kubernetes deployment |
| Git | Source control |
| EF Core CLI: `dotnet tool install --global dotnet-ef` | Apply database migrations |
| Visual Studio 2022+ or VS Code | Optional IDE |

Verify the installation:

```bash
dotnet --version
docker --version
kubectl version --client
git --version
```

---

## 6. Service Ports

Ports used when running locally with `dotnet run` (see each project's `Properties/launchSettings.json`):

| Service | HTTP | HTTPS |
|---|---|---|
| API Gateway | `5070` | `5010` |
| Customer Service | `5067` | `7068` |
| Product Service | `5052` | `7127` |
| Order Service | `5089` | `7254` |

Inside Docker and Kubernetes every service listens on **port `8080`**.

---

## 7. Database Setup

Each service has its own database, created through **EF Core migrations**. The connection string key in every service is:

```text
ConnectionStrings:DefaultConnection
```

| Service | Database | Default connection target (`appsettings.json`) |
|---|---|---|
| Customer Service | `CustomerDb` | SQL Server host `sqlserver,1433` |
| Product Service | `ProductDB` | SQL Server LocalDB `(localdb)\MSSQLLocalDB` |
| Order Service | `orderdb` | SQL Server host `sqlserver,1433` |

> The host name `sqlserver` only resolves inside Docker or Kubernetes. To run Customer or Order Service directly with `dotnet run`, override the connection string (see below).

### Option A: SQL Server in a Docker container

```bash
docker run -d --name sqlserver -p 1433:1433 \
  -e ACCEPT_EULA=Y \
  -e MSSQL_SA_PASSWORD=<YourStrong!Passw0rd> \
  mcr.microsoft.com/mssql/server:2022-latest
```

### Override the connection string (do not commit real passwords)

Use environment variables or .NET user secrets:

```bash
# PowerShell
$env:ConnectionStrings__DefaultConnection="Server=localhost,1433;Database=CustomerDb;User Id=sa;Password=<YourStrong!Passw0rd>;TrustServerCertificate=True;"
```

or

```bash
cd CustomerService
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=CustomerDb;User Id=sa;Password=<YourStrong!Passw0rd>;TrustServerCertificate=True;"
```

### Apply migrations

Run from the repository root, once per service (set the matching connection string first):

```bash
dotnet ef database update --project CustomerService
dotnet ef database update --project Product_Service
dotnet ef database update --project OrderService
```

This creates the databases and the `Customers`, `Products`, `Orders` and `OrderItems` tables.

---

## 8. Build Instructions

From the repository root:

```bash
dotnet restore Order_Management_System.slnx
dotnet build Order_Management_System.slnx
```

Publish a single service (example):

```bash
dotnet publish CustomerService -c Release -o ./publish/customer
```

---

## 9. Run Instructions

Start each service in its own terminal. Use the `http` launch profile (the `https` profile makes the services redirect to HTTPS, which the gateway does not follow).

```bash
dotnet run --project CustomerService --launch-profile http
dotnet run --project Product_Service --launch-profile http
dotnet run --project OrderService    --launch-profile http
dotnet run --project ApiGateway      --launch-profile http
```

Swagger UI for each service (Development environment):

| Service | Swagger URL |
|---|---|
| Customer Service | http://localhost:5067/swagger |
| Product Service | http://localhost:5052/swagger |
| Order Service | http://localhost:5089/swagger |

The API Gateway has no Swagger UI. Check it at:

```text
GET http://localhost:5070/          -> service name and status
GET http://localhost:5070/health    -> { "status": "Healthy" }
```

---

## 10. Test Instructions

### Manual API testing

Use Swagger UI, the `.http` files included in each service (`CustomerService.http`, `Product_Service.http`, `OrderService.http`), curl, or Postman.

Suggested checks:

- **Customer:** create, list, get by id, update, delete, search by city.
- **Product:** create, list, get by id, update, delete (deactivate), filter by category, update stock. Validate: empty name, negative price, negative quantity, unknown id.
- **Order:** create an order, list orders, get by id, update status, cancel, unknown id returns `404`.
- **Gateway:** repeat a few calls through `/gateway/...` and confirm the result matches the direct service call.

### Automated tests

```bash
dotnet test Order_Management_System.slnx
```

> No unit-test project exists in the repository yet (see [Known Limitations](#17-known-limitations-and-assumptions)).

---

## 11. API Endpoint Summary

### Customer Service: `/api/customers`

| Method | Endpoint | Description | Success | Errors |
|---|---|---|---|---|
| POST | `/api/customers` | Create customer | `200` | `400` |
| GET | `/api/customers` | Get all customers | `200` | |
| GET | `/api/customers/{id}` | Get customer by id | `200` | `404` |
| PUT | `/api/customers/{id}` | Update customer | `204` | `400`, `404` |
| DELETE | `/api/customers/{id}` | Delete customer | `204` | `404` |
| GET | `/api/customers/search?city={city}` | Search customers by city | `200` | |

**Customer model:** `CustomerId`, `Name` (required), `Email` (required, valid email), `Phone` (required), `City` (required), `CreatedDate`, `IsActive`.

### Product Service: `/api/products`

| Method | Endpoint | Description | Success | Errors |
|---|---|---|---|---|
| POST | `/api/products` | Add product | `201` | `400` |
| GET | `/api/products` | Get all products | `200` | |
| GET | `/api/products/{id}` | Get product by id | `200` | `404` |
| PUT | `/api/products/{id}` | Update product | `200` | `400`, `404` |
| DELETE | `/api/products/{id}` | Deactivate product (`IsActive = false`) | `204` | `404` |
| GET | `/api/products/category?category={category}` | Filter by category | `200` | |
| PUT | `/api/products/{id}/stock` | Update stock (body: integer quantity) | `200` | `400`, `404` |

**Product model:** `ProductId`, `Name` (required), `Description`, `Price` (>= 0), `AvailableQuantity` (>= 0), `Category`, `IsActive`.

### Order Service: `/api/orders`

| Method | Endpoint | Description | Success | Errors |
|---|---|---|---|---|
| POST | `/api/orders` | Place order | `201` | `400`, `404`, `503` |
| GET | `/api/orders` | Get all orders | `200` | |
| GET | `/api/orders/{id}` | Get order details | `200` | `404` |
| PUT | `/api/orders/{id}/status` | Update order status | `200` | `404` |
| DELETE | `/api/orders/{id}` | Cancel order (status becomes `Cancelled`) | `200` | `404` |

Example request body for `POST /api/orders`:

```json
{
  "customerId": 101,
  "items": [
    { "productId": 501, "quantity": 2 }
  ]
}
```

**Order model:** `OrderId`, `CustomerId`, `OrderDate`, `Status` (default `Pending`), `TotalAmount`, `Items` (`ProductId`, `Quantity`, `UnitPrice`).

---

## 12. API Gateway

The gateway uses **YARP (Yet Another Reverse Proxy)** so that consumers call one address and never need to know where each service runs. Internal service endpoints stay hidden behind the gateway.

### Routes

| Gateway route | Forwarded to |
|---|---|
| `/gateway/customers/{**catch-all}` | `/api/customers/{**catch-all}` on Customer Service |
| `/gateway/products/{**catch-all}` | `/api/products/{**catch-all}` on Product Service |
| `/gateway/orders/{**catch-all}` | `/api/orders/{**catch-all}` on Order Service |

Examples (gateway on `http://localhost:5070`):

```text
GET  /gateway/customers                    -> GET  /api/customers
GET  /gateway/customers/search?city=Delhi  -> GET  /api/customers/search?city=Delhi
GET  /gateway/products/category?category=Books
POST /gateway/orders
```

### How requests are routed

1. A request arrives at the gateway.
2. YARP matches the path against a route in `ApiGateway/appsettings.json` (`ReverseProxy:Routes`).
3. The route's path transform rewrites `/gateway/<name>` to `/api/<name>`.
4. The route's cluster (`ReverseProxy:Clusters`) provides the destination address of the service.
5. The response is returned to the client unchanged.

### Destination addresses

Default addresses in `ApiGateway/appsettings.json` are for local `dotnet run`:

| Cluster | Address |
|---|---|
| `customer-cluster` | `http://localhost:5067/` |
| `product-cluster` | `http://localhost:5052/` |
| `order-cluster` | `http://localhost:5089/` |

When the gateway runs in Docker or Kubernetes, override the addresses with environment variables instead of editing the file:

```text
ReverseProxy__Clusters__customer-cluster__Destinations__customer-service__Address=http://customer-service:8080/
ReverseProxy__Clusters__product-cluster__Destinations__product-service__Address=http://product-service:8080/
ReverseProxy__Clusters__order-cluster__Destinations__order-service__Address=http://orderservice:8080/
```

(The service names above match the Kubernetes Service names in this repository. Product Service is deployed in the `order-management` namespace, so from another namespace use `http://product-service.order-management:8080/`.)

---

## 13. Docker Instructions

Every service has its own `Dockerfile` with the same two-stage pattern:

1. **Build stage** (`dotnet/sdk:10.0`): restore, then publish in Release mode.
2. **Runtime stage** (`dotnet/aspnet:10.0`): copy the published output, set `ASPNETCORE_URLS=http://+:8080`, expose port `8080`, and start the application.

**Image vs container:** an image is a read-only packaged template of the application; a container is a running instance of that image.

### Build images

Run each command from the repository root:

```bash
docker build -t customer-service:latest ./CustomerService
docker build -t product-service:latest  ./Product_Service
docker build -t orderservice:latest     ./OrderService
docker build -t api-gateway:latest      ./ApiGateway
```

### Run containers

```bash
docker run -d --name customer-service -p 8081:8080 -e ASPNETCORE_ENVIRONMENT=Development customer-service:latest
docker run -d --name product-service  -p 8082:8080 -e ASPNETCORE_ENVIRONMENT=Development product-service:latest
docker run -d --name orderservice     -p 8083:8080 -e ASPNETCORE_ENVIRONMENT=Development orderservice:latest
```

`ASPNETCORE_ENVIRONMENT=Development` enables Swagger UI. The database connection string must point to a SQL Server that is reachable from the container, supplied with `-e ConnectionStrings__DefaultConnection="..."`.

### Useful commands

```bash
docker images                 # list images
docker ps                     # running containers
docker ps -a                  # all containers, including stopped ones
docker logs <container-name>  # view logs
docker rm -f <container-name> # remove a container
```

### Basic troubleshooting

- Container exits immediately: run `docker ps -a`, then `docker logs <container-name>`.
- Database errors in the logs: check the connection string and that SQL Server is reachable from the container (a container cannot reach the host's `localhost`; use `host.docker.internal` or a shared Docker network).
- Name already in use: `docker rm -f <container-name>` and run again.
- Port already allocated: choose a different host port in `-p <host>:8080`.

---

## 14. Kubernetes Instructions

Each service contains a Deployment and a Service manifest in its `k8s/` folder. Kubernetes scope is intentionally basic: one replica per service, `NodePort` services, images built locally.

| Service | Manifests |
|---|---|
| Customer Service | `CustomerService/k8s/deployment.yaml`, `CustomerService/k8s/service.yaml` |
| Product Service | `Product_Service/k8s/product-service-deployment.yaml`, `Product_Service/k8s/product-service-service.yaml` |
| Order Service | `OrderService/k8s/orderservice.yaml` (Deployment + Service), `OrderService/k8s/sqlserver.yaml` (SQL Server Deployment + Service) |

### Deploy (Docker Desktop Kubernetes)

Build the images first (see [Docker Instructions](#13-docker-instructions)); the manifests use local images (`imagePullPolicy: IfNotPresent`).

```bash
# Product Service uses the "order-management" namespace
kubectl create namespace order-management

kubectl apply -f OrderService/k8s/sqlserver.yaml

kubectl apply -f CustomerService/k8s/deployment.yaml
kubectl apply -f CustomerService/k8s/service.yaml

kubectl apply -f Product_Service/k8s/product-service-deployment.yaml
kubectl apply -f Product_Service/k8s/product-service-service.yaml

kubectl apply -f OrderService/k8s/orderservice.yaml
```

### Inspect

```bash
kubectl get pods
kubectl get deployments
kubectl get services
kubectl get pods -n order-management      # Product Service
kubectl logs <pod-name>
```

### Access a service locally

```bash
kubectl port-forward service/customer-service 8091:8080
kubectl port-forward service/orderservice 8093:8080
kubectl port-forward service/product-service 8092:8080 -n order-management
```

Then open for example `http://localhost:8092/swagger/index.html`.

The expected flow:

```text
Source Code -> dotnet build / publish -> Docker Image -> Container -> Kubernetes Pod -> Kubernetes Service
```

---

## 15. NuGet Packages

| Project | Package | Version | Purpose |
|---|---|---|---|
| ApiGateway | Yarp.ReverseProxy | 2.3.0 | Reverse proxy / API Gateway |
| CustomerService | Microsoft.EntityFrameworkCore.SqlServer | 10.0.12 | EF Core SQL Server provider |
| CustomerService | Microsoft.EntityFrameworkCore.Design | 10.0.12 | EF Core migrations design-time support |
| CustomerService | Microsoft.AspNetCore.OpenApi | 10.0.10 | OpenAPI support |
| CustomerService | Swashbuckle.AspNetCore | 10.2.3 | Swagger UI |
| Product_Service | Microsoft.EntityFrameworkCore.SqlServer | 10.0.12 | EF Core SQL Server provider |
| Product_Service | Microsoft.EntityFrameworkCore.Tools | 10.0.12 | Migration tooling |
| Product_Service | Microsoft.AspNetCore.OpenApi | 10.0.11 | OpenAPI support |
| Product_Service | Swashbuckle.AspNetCore | 10.2.3 | Swagger UI |
| OrderService | Microsoft.EntityFrameworkCore.SqlServer | 10.0.0 | EF Core SQL Server provider |
| OrderService | Microsoft.EntityFrameworkCore.Tools | 10.0.0 | Migration tooling |
| OrderService | Microsoft.OpenApi | 2.7.5 | OpenAPI models |
| OrderService | Swashbuckle.AspNetCore | 10.0.1 | Swagger UI |

Versions are defined in each project's `.csproj` file. Add a package with the CLI, for example:

```bash
dotnet add ApiGateway package Yarp.ReverseProxy --version 2.3.0
```

---

## 16. Git Workflow

Branching model:

```text
main
 ├── feature/customer-service
 ├── feature/product-service
 ├── feature/order-service
 └── feature/api-gateway
```

Typical flow:

```bash
git clone https://github.com/gautam7379/Order_Management_System.git
git checkout -b feature/<name>
git add <files>
git commit -m "meaningful message"
git push -u origin feature/<name>
# open a Pull Request on GitHub, review, merge into main
git checkout main
git pull
```

Service ownership:

| Service | Owner |
|---|---|
| Customer Service | Candidate 1 |
| Product Service | Candidate 2 |
| Order Service | Candidate 3 |
| API Gateway, Docker and Kubernetes integration | All three (collaborative) |

---

## 17. Known Limitations and Assumptions

- **Order Service integration:** the `CustomerServiceClient` and `ProductServiceClient` classes exist, but they are not yet registered or called by the order creation workflow in this repository. Currently an order is saved without validating the customer or the product, and `UnitPrice` and `TotalAmount` are stored as `0`. Completing the Customer/Product validation, price lookup and stock check is pending.
- **Secrets in configuration:** the default `appsettings.json` files of Customer and Order Service contain development database passwords, and `OrderService/k8s/sqlserver.yaml` contains the SQL Server SA password. These are development placeholders only; replace them with environment variables, user secrets or Kubernetes Secrets before any real use, and rotate the passwords.
- **Customer delete** permanently removes the record, while Product delete only deactivates it (`IsActive = false`).
- **Product category filter** is exposed as `/api/products/category?category={category}` (separate Swagger operation) rather than `/api/products?category={category}`.
- **Order status** values are not restricted to a fixed list.
- **No automated tests:** there is currently no unit-test project.
- **Kubernetes:** intended for local Docker Desktop Kubernetes; Product Service is in the `order-management` namespace while the other services use the `default` namespace. The API Gateway does not yet have Kubernetes manifests.
- **Authentication and authorisation** are not implemented.
- **HTTPS:** the gateway forwards to the services over HTTP in local and cluster setups; use the `http` launch profile when running locally.
