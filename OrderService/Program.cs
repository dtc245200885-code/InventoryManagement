
using Grpc.Net.Client;
using InventoryGrpc = InventoryService.Inventory;
using InventoryProto = InventoryService;

// Cau hinh Order Service
var builder = WebApplication.CreateBuilder(args);

// Ket noi Inventory Service qua gRPC
builder.Services.AddSingleton<GrpcChannel>(_ =>
    GrpcChannel.ForAddress("http://localhost:5048"));

builder.Services.AddSingleton<InventoryGrpc.InventoryClient>(sp =>
    new InventoryGrpc.InventoryClient(
        sp.GetRequiredService<GrpcChannel>()));

var app = builder.Build();

// Danh sach don hang tam thoi
var orders = new List<Order>();
int nextOrderId = 1;

// API 1: Tao don hang
app.MapPost("/orders", async (
    CreateOrderRequest request,
    InventoryGrpc.InventoryClient inventoryClient) =>
{
    if (request.ProductId <= 0 || request.Quantity <= 0)
    {
        return Results.BadRequest(new
        {
            message = "Ma san pham va so luong phai hop le"
        });
    }

    try
    {
        // Buoc 1: Kiem tra ton kho
        var stockResult = await inventoryClient.CheckStockAsync(
            new InventoryProto.StockRequest
            {
                ProductId = request.ProductId,
                Quantity = request.Quantity
            });

        if (!stockResult.Available)
        {
            return Results.BadRequest(new
            {
                message = stockResult.Message,
                availableStock = stockResult.Stock
            });
        }

        // Buoc 2: Giu hang
        var reserveResult = await inventoryClient.ReserveStockAsync(
            new InventoryProto.ReserveRequest
            {
                ProductId = request.ProductId,
                Quantity = request.Quantity
            });

        if (!reserveResult.Success)
        {
            return Results.Conflict(new
            {
                message = reserveResult.Message,
                remainingStock = reserveResult.RemainingStock
            });
        }

        // Buoc 3: Tao don hang
        var order = new Order
        {
            Id = nextOrderId++,
            ProductId = request.ProductId,
            Quantity = request.Quantity,
            Status = "Confirmed",
            CreatedAt = DateTime.UtcNow
        };

        orders.Add(order);

        return Results.Created(
            $"/orders/{order.Id}",
            new
            {
                order,
                message = "Tao don hang thanh cong",
                remainingStock = reserveResult.RemainingStock
            });
    }
    catch (Grpc.Core.RpcException ex)
    {
        return Results.Problem(
            title: "Khong ket noi duoc Inventory Service",
            detail: ex.Status.Detail,
            statusCode: 503);
    }
});

// API 2: Xem danh sach don hang
app.MapGet("/orders", () =>
{
    return Results.Ok(orders);
});

// API 3: Xem chi tiet don hang
app.MapGet("/orders/{id:int}", (int id) =>
{
    var order = orders.FirstOrDefault(o => o.Id == id);

    if (order == null)
    {
        return Results.NotFound(new
        {
            message = "Khong tim thay don hang"
        });
    }

    return Results.Ok(order);
});

// Chay Order Service
app.Run("http://localhost:5050");

// Model don hang
public class Order
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public string Status { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

// Du lieu nhan tu Postman
public record CreateOrderRequest(int ProductId, int Quantity);
