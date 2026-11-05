# ShopFlow

Online store: products, orders and an admin page.

- `api/` - backend (ASP.NET Core)
- `web/` - frontend (Next.js)

## Run

Requires the .NET 8 SDK and Node.

```
cd api/src/ProductsApi
dotnet run
```

The API listens on http://localhost:5000. Swagger is at /swagger.

```
cd web
npm start
```
