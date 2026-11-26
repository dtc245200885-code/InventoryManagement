
using Grpc.Core;
using InventoryService.Data;

namespace InventoryService.Services;

public class InventoryGrpcService : Inventory.InventoryBase
{
    // Khoa dong bo khi cap nhat ton kho
    private static readonly object inventoryLock = new();

    // =====================================
    // 1. KIEM TRA TON KHO
    // =====================================

    public override Task<StockResponse> CheckStock(
        StockRequest request,
        ServerCallContext context)
    {
        lock (inventoryLock)
        {
            if (request.Quantity <= 0)
            {
                return Task.FromResult(new StockResponse
                {
                    Available = false,
                    Stock = 0,
                    Message = "So luong phai lon hon 0"
                });
            }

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
    }

    // =====================================
    // 2. GIU HANG
    // =====================================

    public override Task<ReserveResponse> ReserveStock(
        ReserveRequest request,
        ServerCallContext context)
    {
        lock (inventoryLock)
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

            // Tru ton kho
            product.Stock -= request.Quantity;

            return Task.FromResult(new ReserveResponse
            {
                Success = true,
                RemainingStock = product.Stock,
                Message = "Giu hang thanh cong"
            });
        }
    }

    // =====================================
    // 3. HOAN TRA HANG
    // =====================================

    public override Task<ReleaseStockResponse> ReleaseStock(
        ReleaseStockRequest request,
        ServerCallContext context)
    {
        lock (inventoryLock)
        {
            var product = InventoryStore.Products
                .FirstOrDefault(p => p.Id == request.ProductId);

            if (product == null)
            {
                return Task.FromResult(new ReleaseStockResponse
                {
                    Success = false,
                    RemainingStock = 0,
                    Message = "Khong tim thay san pham"
                });
            }

            if (request.Quantity <= 0)
            {
                return Task.FromResult(new ReleaseStockResponse
                {
                    Success = false,
                    RemainingStock = product.Stock,
                    Message = "So luong hoan tra khong hop le"
                });
            }

            // Cong lai ton kho
            product.Stock += request.Quantity;

            return Task.FromResult(new ReleaseStockResponse
            {
                Success = true,
                RemainingStock = product.Stock,
                Message = "Hoan tra hang thanh cong"
            });
        }
    }
}
