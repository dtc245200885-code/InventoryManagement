
using InventoryService.Services;
using InventoryService.Data;
using InventoryService.Models;
using Microsoft.AspNetCore.Server.Kestrel.Core;

var builder = WebApplication.CreateBuilder(args);

// Cau hinh cong gRPC va REST
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5048, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });

    options.ListenLocalhost(5049, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http1;
    });
});

// Dang ky gRPC
builder.Services.AddGrpc();

var app = builder.Build();

// Dang ky gRPC Service
app.MapGrpcService<InventoryGrpcService>();
app.MapGrpcService<InventoryGrpcService>();
app.MapGet("/", () =>
    "Communication with gRPC endpoints must be made through a gRPC client.");

// API 1: Xem danh sach san pham
app.MapGet("/products", () =>
{
    return Results.Ok(InventoryStore.Products);
});

// API 2: Xem chi tiet san pham theo ID
app.MapGet("/products/{id:int}", (int id) =>
{
    var product = InventoryStore.Products
        .FirstOrDefault(p => p.Id == id);

    if (product == null)
    {
        return Results.NotFound(new
        {
            message = "Khong tim thay san pham"
        });
    }

    return Results.Ok(product);
});

// API 3: Them san pham moi
app.MapPost("/products", (Product newProduct) =>
{
    if (string.IsNullOrWhiteSpace(newProduct.Name))
    {
        return Results.BadRequest(new
        {
            message = "Ten san pham khong duoc de trong"
        });
    }

    newProduct.Id = InventoryStore.Products.Count == 0
        ? 1
        : InventoryStore.Products.Max(p => p.Id) + 1;

    InventoryStore.Products.Add(newProduct);

    return Results.Created(
        $"/products/{newProduct.Id}",
        newProduct
    );
});

// CHI DAT app.Run() O CUOI CUNG
app.Run();
