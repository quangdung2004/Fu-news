using Assignment1.Models;
using Assignment1.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace Assignment1.Repositories.Imp
{
    public class NewsArticleRepository : INewsArticleRepository
    {
        private readonly FunewsManagementContext _context;

        public NewsArticleRepository(FunewsManagementContext context)
        {
            _context = context;
        }

        // ==========================
        // IQueryable (CHO REPORT / ANALYTICS)
        // ==========================

        // Default: không include tags (nhẹ hơn)
        public IQueryable<NewsArticle> GetNewsArticlesQueryable()
        {
            return GetNewsArticlesQueryable(includeTags: false);
        }

        public IQueryable<NewsArticle> GetNewsArticlesQueryable(bool includeTags = false)
        {
            IQueryable<NewsArticle> query = _context.NewsArticles
                .Include(n => n.Category)
                .Include(n => n.CreatedBy);   // Report cần AccountName

            if (includeTags)
            {
                query = query.Include(n => n.Tags);
            }

            return query;
        }

        // ==========================
        // CRUD METHODS
        // ==========================

        public async Task<List<NewsArticle>> GetNewsArticlesAsync()
        {
            return await _context.NewsArticles
                .Include(n => n.Category)
                .Include(n => n.CreatedBy)
                .Include(n => n.Tags)
                .ToListAsync();
        }

        public async Task<NewsArticle?> GetNewsArticleByIdAsync(string id, bool includeTags = false)
        {
            var query = GetNewsArticlesQueryable(includeTags);
            return await query.FirstOrDefaultAsync(n => n.NewsArticleId == id);
        }

        public async Task<NewsArticle?> GetNewsArticleByIdNoTrackingAsync(string id)
        {
            return await _context.NewsArticles
                .AsNoTracking()
                .Include(n => n.Category)
                .Include(n => n.CreatedBy)
                .Include(n => n.Tags)
                .FirstOrDefaultAsync(n => n.NewsArticleId == id);
        }

        public async Task<NewsArticle> AddNewsArticleAsync(NewsArticle article)
        {
            _context.NewsArticles.Add(article);
            await _context.SaveChangesAsync();
            return article;
        }

        public async Task UpdateNewsArticleAsync(NewsArticle article)
        {
            _context.NewsArticles.Update(article);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteNewsArticleAsync(string id)
        {
            var entity = await _context.NewsArticles.FindAsync(id);
            if (entity != null)
            {
                _context.NewsArticles.Remove(entity);
                await _context.SaveChangesAsync();
            }
        }
    }
}