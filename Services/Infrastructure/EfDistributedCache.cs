using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UT_WMSDotnet.Data;
using UT_WMSDotnet.Models;
using Microsoft.EntityFrameworkCore;

namespace WMS_UnitedTracors_Blazor.Services
{
    public class EfDistributedCache : IDistributedCache
    {
        private readonly IServiceScopeFactory _scopeFactory;

        public EfDistributedCache(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        public byte[]? Get(string key)
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var item = dbContext.SessionCaches.AsNoTracking().FirstOrDefault(c => c.Id == key);

            if (item == null)
            {
                return null;
            }

            if (item.AbsoluteExpiration.HasValue && item.AbsoluteExpiration.Value <= DateTimeOffset.UtcNow)
            {
                return null;
            }

            if (item.ExpiresAtTime <= DateTimeOffset.UtcNow)
            {
                return null;
            }

            // Update sliding expiration if needed
            if (item.SlidingExpirationInSeconds.HasValue)
            {
                Refresh(key);
            }

            return item.Value;
        }

        public async Task<byte[]?> GetAsync(string key, CancellationToken token = default)
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var item = await dbContext.SessionCaches.AsNoTracking().FirstOrDefaultAsync(c => c.Id == key, token);

            if (item == null)
            {
                return null;
            }

            if (item.AbsoluteExpiration.HasValue && item.AbsoluteExpiration.Value <= DateTimeOffset.UtcNow)
            {
                return null;
            }

            if (item.ExpiresAtTime <= DateTimeOffset.UtcNow)
            {
                return null;
            }

            if (item.SlidingExpirationInSeconds.HasValue)
            {
                await RefreshAsync(key, token);
            }

            return item.Value;
        }

        public void Refresh(string key)
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var item = dbContext.SessionCaches.FirstOrDefault(c => c.Id == key);

            if (item != null && item.SlidingExpirationInSeconds.HasValue)
            {
                item.ExpiresAtTime = DateTimeOffset.UtcNow.AddSeconds(item.SlidingExpirationInSeconds.Value);
                dbContext.SaveChanges();
            }
        }

        public async Task RefreshAsync(string key, CancellationToken token = default)
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var item = await dbContext.SessionCaches.FirstOrDefaultAsync(c => c.Id == key, token);

            if (item != null && item.SlidingExpirationInSeconds.HasValue)
            {
                item.ExpiresAtTime = DateTimeOffset.UtcNow.AddSeconds(item.SlidingExpirationInSeconds.Value);
                await dbContext.SaveChangesAsync(token);
            }
        }

        public void Remove(string key)
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var item = dbContext.SessionCaches.FirstOrDefault(c => c.Id == key);

            if (item != null)
            {
                dbContext.SessionCaches.Remove(item);
                dbContext.SaveChanges();
            }
        }

        public async Task RemoveAsync(string key, CancellationToken token = default)
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var item = await dbContext.SessionCaches.FirstOrDefaultAsync(c => c.Id == key, token);

            if (item != null)
            {
                dbContext.SessionCaches.Remove(item);
                await dbContext.SaveChangesAsync(token);
            }
        }

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options)
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            
            var item = dbContext.SessionCaches.FirstOrDefault(c => c.Id == key);
            
            if (item == null)
            {
                item = new AppSessionCache { Id = key };
                dbContext.SessionCaches.Add(item);
            }

            item.Value = value;
            
            if (options.AbsoluteExpiration.HasValue)
            {
                item.AbsoluteExpiration = options.AbsoluteExpiration.Value;
                item.ExpiresAtTime = options.AbsoluteExpiration.Value;
            }
            else if (options.AbsoluteExpirationRelativeToNow.HasValue)
            {
                item.AbsoluteExpiration = DateTimeOffset.UtcNow.Add(options.AbsoluteExpirationRelativeToNow.Value);
                item.ExpiresAtTime = item.AbsoluteExpiration.Value;
            }

            if (options.SlidingExpiration.HasValue)
            {
                item.SlidingExpirationInSeconds = (long)options.SlidingExpiration.Value.TotalSeconds;
                item.ExpiresAtTime = DateTimeOffset.UtcNow.Add(options.SlidingExpiration.Value);
            }

            // Fallback default expiration if none is set
            if (!options.AbsoluteExpiration.HasValue && !options.AbsoluteExpirationRelativeToNow.HasValue && !options.SlidingExpiration.HasValue)
            {
                item.ExpiresAtTime = DateTimeOffset.UtcNow.AddHours(1);
            }

            dbContext.SaveChanges();
        }

        public async Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            
            var item = await dbContext.SessionCaches.FirstOrDefaultAsync(c => c.Id == key, token);
            
            if (item == null)
            {
                item = new AppSessionCache { Id = key };
                dbContext.SessionCaches.Add(item);
            }

            item.Value = value;
            
            if (options.AbsoluteExpiration.HasValue)
            {
                item.AbsoluteExpiration = options.AbsoluteExpiration.Value;
                item.ExpiresAtTime = options.AbsoluteExpiration.Value;
            }
            else if (options.AbsoluteExpirationRelativeToNow.HasValue)
            {
                item.AbsoluteExpiration = DateTimeOffset.UtcNow.Add(options.AbsoluteExpirationRelativeToNow.Value);
                item.ExpiresAtTime = item.AbsoluteExpiration.Value;
            }

            if (options.SlidingExpiration.HasValue)
            {
                item.SlidingExpirationInSeconds = (long)options.SlidingExpiration.Value.TotalSeconds;
                item.ExpiresAtTime = DateTimeOffset.UtcNow.Add(options.SlidingExpiration.Value);
            }

            // Fallback default expiration if none is set
            if (!options.AbsoluteExpiration.HasValue && !options.AbsoluteExpirationRelativeToNow.HasValue && !options.SlidingExpiration.HasValue)
            {
                item.ExpiresAtTime = DateTimeOffset.UtcNow.AddHours(1);
            }

            await dbContext.SaveChangesAsync(token);
        }
    }
}
