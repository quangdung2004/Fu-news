using Assignment1.Models;
using Assignment1.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Routing.Controllers;

namespace Assignment1.Controllers
{
    public class NewsArticlesController : ODataController
    {
        private readonly INewsArticleService _articleService;

        public NewsArticlesController(INewsArticleService newsArticleService)
        {
            _articleService = newsArticleService;
        }

        // ✅ OData: MUST return IQueryable<Entity>
        [EnableQuery]
        public IQueryable<NewsArticle> Get(
            [FromQuery] string? search,
            [FromQuery] string? categoryName,
            [FromQuery] string? tagName,
            [FromQuery] short? createdById,
            [FromQuery] DateTime? createdDateStart,
            [FromQuery] DateTime? createdDateEnd)
        {
            var query = _articleService.GetNewsArticles().AsQueryable();

            // Global search
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.ToLower();
                query = query.Where(x =>
                    (x.NewsTitle != null && x.NewsTitle.ToLower().Contains(s)) ||
                    (x.Headline != null && x.Headline.ToLower().Contains(s)) ||
                    (x.NewsContent != null && x.NewsContent.ToLower().Contains(s))
                );
            }

            // Filter CategoryName
            if (!string.IsNullOrWhiteSpace(categoryName))
            {
                query = query.Where(x =>
                    x.Category != null &&
                    x.Category.CategoryName.Contains(categoryName));
            }

            // Filter TagName
            if (!string.IsNullOrWhiteSpace(tagName))
            {
                query = query.Where(x =>
                    x.Tags.Any(t => t.TagName.Contains(tagName)));
            }

            // Filter CreatedBy
            if (createdById.HasValue)
            {
                query = query.Where(x => x.CreatedById == createdById.Value);
            }

            // Filter CreatedDate range
            if (createdDateStart.HasValue)
            {
                query = query.Where(x => x.CreatedDate >= createdDateStart.Value);
            }

            if (createdDateEnd.HasValue)
            {
                query = query.Where(x => x.CreatedDate <= createdDateEnd.Value);
            }

            // ❌ NO ToList()
            // ❌ NO DTO
            // ✅ return Entity IQueryable
            return query;
        }
    }
}
