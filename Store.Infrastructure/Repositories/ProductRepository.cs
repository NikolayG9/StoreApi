using Microsoft.EntityFrameworkCore;
using Store.Domain.Entities;
using Store.Domain.Repositories;
using Store.Infrastructure.Persistence;

namespace Store.Infrastructure.Repositories
{
    internal class ProductRepository(StoreDbContext dbContext) : IProductRepository
    {
        public async Task<IEnumerable<Product>> GetByCollectionIdAsync(int collectionId, CancellationToken cancellationToken)
        {
            var products = await dbContext.Products
                                    .Where(x => x.CollectionId == collectionId)
                                    .Include(y => y.Images.Where(i => i.IsMain == true))
                                    .ToListAsync();
            
            // Hide the prices for unauthorized users
            foreach(var product in products)
            {
                product.Price = 0;
                product.Discount = 0;
            }
            
            return products;
        }

        public async Task<(IEnumerable<Product>, int)> GetByCollectionIdWithParamsAsync(int collectionId, string? searchPhrase, int pageSize, int pageNumber, CancellationToken cancellationToken)
        {
            var searchPhraseLower = searchPhrase?.ToLower();

            var baseQuery = dbContext.Products.Where(x => x.CollectionId == collectionId && searchPhrase == null || (x.Name.ToLower().Contains(searchPhraseLower)));

            var totalCount = await baseQuery.CountAsync();

            var products = await baseQuery
                .Skip(pageSize * (pageNumber - 1))
                .Take(pageSize)
                .ToListAsync();
            
            return (products, totalCount);
        }

        public async Task<IEnumerable<Product>> GetSoftDeletedProductsByCollectionIdAsync(int collectionId, CancellationToken cancellationToken)
        {
            var products = await dbContext.Products
                        .Where(x => x.CollectionId == collectionId)
                        .Include(y => y.Images.Where(i => i.IsMain == true))
                        .ToListAsync();
            
            return products;
        }

        public async Task<Product?> GetByIdAsync(int productId, CancellationToken cancellationToken)
        {
            var product = await dbContext.Products
                                         .Include(x => x.Images)
                                         .Include(y => y.ProductColors)
                                         .ThenInclude(pc => pc.Color)
                                         .FirstOrDefaultAsync(p => p.Id == productId);
            
            return product;
        }

        public async Task<bool> IsAnyProductByIdAsync(int productId, CancellationToken cancellationToken)
        {
            return await dbContext.Products.AnyAsync(x => x.Id == productId, cancellationToken);
        }

        public async Task<Product> AddProductAsync(Product product, CancellationToken cancellationToken)
        {
            product.CreatedAt = DateTime.UtcNow;

            await dbContext.Products.AddAsync(product);
            await dbContext.SaveChangesAsync();

            return product;
        }

        public async Task AddProductImageAsync(Image image, CancellationToken cancellationToken)
        {
            await dbContext.Images.AddAsync(image, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<Product> UpdateProductAsync(Product product, CancellationToken cancellationToken)
        {
            var existingProduct = await dbContext.Products
                                                 .Include(x => x.Images)
                                                 .Include(y => y.ProductColors)
                                                 .ThenInclude(pc => pc.Color)
                                                 .FirstAsync(x => x.Id == product.Id);

            // Update properties
            existingProduct.Name = product.Name;
            existingProduct.Description = product.Description;
            existingProduct.ProductType = product.ProductType;
            existingProduct.Price = product.Price;
            existingProduct.Discount = product.Discount;
            existingProduct.CollectionId = product.CollectionId;

            // Handle Colors (many-to-many)
            var existingColorIds = existingProduct.ProductColors.Select(pc => pc.ColorId).ToList();
            var newColorIds = product.ProductColors.Select(pc => pc.ColorId).ToList();

            // Remove unassigned colors
            var toRemove = existingProduct.ProductColors
                                          .Where(pc => !newColorIds.Contains(pc.ColorId))
                                          .ToList();
            foreach (var pc in toRemove)
                existingProduct.ProductColors.Remove(pc);

            // Add newly assigned colors
            var toAdd = newColorIds
                        .Where(id => !existingColorIds.Contains(id))
                        .Select(id => new ProductColor
                        {
                            ProductId = existingProduct.Id,
                            ColorId = id
                        });

            foreach (var pc in toAdd)
                existingProduct.ProductColors.Add(pc);

            await dbContext.SaveChangesAsync();

            return existingProduct;
        }

        public async Task UpdateProductImageAsync(Image image, CancellationToken cancellationToken)
        {
            dbContext.Images.Update(image);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task DeleteAsync(Product product, CancellationToken cancellationToken)
        {
            dbContext.Products.Remove(product);
            await dbContext.SaveChangesAsync();
        }

        public async Task DeleteProductImageAsync(Image image, CancellationToken cancellationToken)
        {
            dbContext.Images.Remove(image);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
