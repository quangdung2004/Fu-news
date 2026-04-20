using Assignment1.Constant;
using Assignment1.CustomException;
using Assignment1.Models;
using Assignment1.Repositories.Interface;
using Assignment1.Services.Interface;
using Assignment1.Mapper;
using Assignment1.dto.response;
using Microsoft.AspNetCore.SignalR;
using Assignment1.Hubs;

namespace Assignment1.Services.Imp
{
    public class NewsArticleService : INewsArticleService
    {
        private readonly INewsArticleRepository _newsArticleRepository;
        private readonly ITagRepository _tagRepository;
        private readonly IHubContext<NotificationHub> _hub;

        public NewsArticleService(
            INewsArticleRepository newsArticleRepository,
            ITagRepository tagRepository,
            IHubContext<NotificationHub> hub)
        {
            _newsArticleRepository = newsArticleRepository;
            _tagRepository = tagRepository;
            _hub = hub;
        }

        // ✅ dùng khi cần Tags/Category (detail + related)
        private NewsArticle FindWithInclude(string id)
        {
            var article = _newsArticleRepository
                .GetNewsArticleByIdAsync(id, includeTags: true) // bạn đã có includeTags
                .GetAwaiter().GetResult();

            if (article == null) throw new AppException(Fail.FAIL_GET_ARTICLE);
            return article;
        }

        public NewsArticle Find(string id)
        {
            // Nếu muốn Find luôn có tags thì gọi FindWithInclude luôn cho chắc
            return FindWithInclude(id);
        }

        public List<NewsArticle> GetRelatedArticles(string id, int top = 3)
        {
            var current = FindWithInclude(id);

            var currentCategoryId = current.CategoryId;
            var tagIds = current.Tags.Select(t => t.TagId).ToList();

            // ✅ Quan trọng: queryable phải include Tags (và Category nếu bạn cần map)
            var query = _newsArticleRepository.GetNewsArticlesQueryable(includeTags: true);

            var related = query
                .Where(a => a.NewsStatus == true)
                .Where(a => a.NewsArticleId != id)
                .Where(a =>
                    a.CategoryId == currentCategoryId
                    || a.Tags.Any(t => tagIds.Contains(t.TagId))
                )
                .OrderByDescending(a => a.CreatedDate)
                .Take(top)
                .ToList();

            return related;
        }

        // tiện cho controller trả DTO
        public Task<List<NewsArticleResponseDto>> GetRelatedDtoAsync(string id, int top = 3)
        {
            var related = GetRelatedArticles(id, top)
                .Select(r => MapHelperNewsArticle.GetResponseFromOrigin(r))
                .ToList();

            return Task.FromResult(related);
        }

        public NewsArticle Add(NewsArticle newNewsArticle, List<int>? tagIds)
        {
            if (tagIds != null)
            {
                var tags = _tagRepository.GetTagsAsync().GetAwaiter().GetResult();
                var tagsToAdd = tags.Where(t => tagIds.Contains(t.TagId)).ToList();
                foreach (var tag in tagsToAdd)
                {
                    newNewsArticle.Tags.Add(tag);
                }
            }

            var created = _newsArticleRepository.AddNewsArticleAsync(newNewsArticle).GetAwaiter().GetResult();

            // ✅ SignalR notify: bài mới được tạo
            _hub.Clients.All.SendAsync("NewArticle", new
            {
                id = created.NewsArticleId,
                title = created.NewsTitle,
                createdAt = created.CreatedDate,
                status = created.NewsStatus
            }).GetAwaiter().GetResult();

            return created;
        }

        public void Update(NewsArticle newNewsArticle, List<int>? tagIds)
        {
            try
            {
                // ✅ update tags phải chắc entity đang được tracking + include Tags
                // nếu newNewsArticle từ controller lấy bằng FindWithInclude thì OK
                if (tagIds != null)
                {
                    newNewsArticle.Tags.Clear();

                    var tags = _tagRepository.GetTagsAsync().GetAwaiter().GetResult();
                    var tagsToAdd = tags.Where(t => tagIds.Contains(t.TagId)).ToList();
                    foreach (var tag in tagsToAdd)
                    {
                        newNewsArticle.Tags.Add(tag);
                    }
                }

                _newsArticleRepository.UpdateNewsArticleAsync(newNewsArticle).GetAwaiter().GetResult();
            }
            catch
            {
                throw new AppException(Fail.FAIL_UPDATE);
            }
        }

        public void Delete(string id)
        {
            var newsArticle = _newsArticleRepository
                .GetNewsArticleByIdAsync(id, includeTags: true)
                .GetAwaiter().GetResult();

            if (newsArticle == null)
                throw new AppException(Fail.FAIL_GET_ARTICLE);

            newsArticle.Tags?.Clear();
            _newsArticleRepository.UpdateNewsArticleAsync(newsArticle).GetAwaiter().GetResult();
            _newsArticleRepository.DeleteNewsArticleAsync(id).GetAwaiter().GetResult();
        }

        public List<NewsArticle> GetNewsArticles()
        {
            return _newsArticleRepository.GetNewsArticlesAsync().GetAwaiter().GetResult();
        }

        public NewsArticle Duplicate(string id, short createdById)
        {
            var original = _newsArticleRepository.GetNewsArticleByIdNoTrackingAsync(id).GetAwaiter().GetResult();
            if (original == null) throw new AppException(Fail.FAIL_GET_ARTICLE);

            var duplicated = new NewsArticle
            {
                NewsArticleId = Guid.NewGuid().ToString("N").Substring(0, 20),
                NewsTitle = original.NewsTitle + " (Copy)",
                Headline = original.Headline,
                NewsContent = original.NewsContent,
                NewsSource = original.NewsSource,
                CategoryId = original.CategoryId,
                NewsStatus = original.NewsStatus,
                CreatedDate = DateTime.Now,
                CreatedById = createdById == 999 ? null : createdById,
                ModifiedDate = DateTime.Now,
                UpdatedById = createdById == 999 ? null : createdById,
                Tags = new List<Tag>()
            };

            if (original.Tags != null && original.Tags.Any())
            {
                var tagIds = original.Tags.Select(t => t.TagId).ToList();
                var allTags = _tagRepository.GetTagsAsync().GetAwaiter().GetResult();
                var tagsToAdd = allTags.Where(t => tagIds.Contains(t.TagId)).ToList();
                foreach (var tag in tagsToAdd)
                {
                    duplicated.Tags.Add(tag);
                }
            }

            return _newsArticleRepository.AddNewsArticleAsync(duplicated).GetAwaiter().GetResult();
        }

        public List<NewsArticle> GetRelatedArticles(string id)
        {
            return GetRelatedArticles(id, 3);
        }
    }
}
