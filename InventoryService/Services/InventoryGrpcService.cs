
using Grpc.Core;
using InventoryService.Data;

namespace InventoryService.Services;

public class InventoryGrpcService : Inventory.InventoryBase
{
    // API gRPC: Kiểm tra tồn kho
    public override Task<StockResponse> CheckStock(
        StockRequest request,
        ServerCallContext context)
    {
        var product = InventoryStore.Products
            .FirstOrDefault(p => p.Id == request.ProductId);

        if (product == null)
        {
            return Task.FromResult(new StockResponse
            {
                Available = false,
                Stock = 0,
                Message = "Khong tim thay san pham"
            });
        }

        bool available = product.Stock >= request.Quantity;

        return Task.FromResult(new StockResponse
        {
            Available = available,
            Stock = product.Stock,
            Message = available
                ? "San pham du hang"
                : "Khong du so luong ton kho"
        });
    }

    // API gRPC: Giữ hàng
    public override Task<ReserveResponse> ReserveStock(
        ReserveRequest request,
        ServerCallContext context)
    {
        var product = InventoryStore.Products
            .FirstOrDefault(p => p.Id == request.ProductId);

        if (product == null)
        {
            return Task.FromResult(new ReserveResponse
            {
                Success = false,
                RemainingStock = 0,
                Message = "Khong tim thay san pham"
            });
        }

        if (request.Quantity <= 0)
        {
            return Task.FromResult(new ReserveResponse
            {
                Success = false,
                RemainingStock = product.Stock,
                Message = "So luong phai lon hon 0"
            });
        }

        if (product.Stock < request.Quantity)
        {
            return Task.FromResult(new ReserveResponse
            {
                Success = false,
                RemainingStock = product.Stock,
                Message = "Khong du hang trong kho"
            });
        }

        product.Stock -= request.Quantity;

        return Task.FromResult(new ReserveResponse
        {
            Success = true,
            RemainingStock = product.Stock,
            Message = "Giu hang thanh cong"
        });
    }
}
