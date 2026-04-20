using Assignment1.Models;

namespace Assignment1.Repositories.Interface
{
    public interface INewsArticleRepository
    {
        Task<List<NewsArticle>> GetNewsArticlesAsync();
        Task<NewsArticle?> GetNewsArticleByIdAsync(string id, bool includeTags = false);

        Task<NewsArticle?> GetNewsArticleByIdNoTrackingAsync(string id);
        Task<NewsArticle> AddNewsArticleAsync(NewsArticle article);
        Task UpdateNewsArticleAsync(NewsArticle article);
        Task DeleteNewsArticleAsync(string id);
        IQueryable<NewsArticle> GetNewsArticlesQueryable();
        IQueryable<NewsArticle> GetNewsArticlesQueryable(bool includeTags = false);
       


    }
}
