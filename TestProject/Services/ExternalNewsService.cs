using Microsoft.EntityFrameworkCore.Storage.ValueConversion.Internal;
using System.Diagnostics;
using System.ServiceModel.Syndication;
using System.Xml;
using TestProject.Models;
using static Umbraco.Cms.Core.Constants.HttpContext;
using TestProject.Extensions;

namespace TestProject.Services
{
    public class ExternalNewsService
    {
        private readonly HttpClient _httpClient;

        public ExternalNewsService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<ExternalNewsItem>> GetNewsItems(string feedUrl)
        {
            List<ExternalNewsItem> items = new();

            // Ensure if we have cache feed, and was updated today,
            // we can use it instead of fetching from the source
            
            var cacheFilePath = GetCacheFilePath(feedUrl);

            if (File.Exists(cacheFilePath) &&
                File.GetLastWriteTime(cacheFilePath).Date == DateTime.Now.Date)
            {
                return ReadNewsItemsFromCache(feedUrl);
            }
                
            return await FetchNewsItems(feedUrl);
            
        }

        public List<ExternalNewsItem> ReadNewsItemsFromCache(string feedUrl)
        {
            List<ExternalNewsItem> items = new();

            var cacheFilePath = GetCacheFilePath(feedUrl);
            if (File.Exists(cacheFilePath))
            {
                using FileStream fileStream = File.OpenRead(cacheFilePath);
                using XmlReader reader = XmlReader.Create(fileStream);
                SyndicationFeed feed = SyndicationFeed.Load(reader);
                items = MapToExternalNewsItemList(feed);
                
            }

            return items;
        }

        public async Task<List<ExternalNewsItem>> FetchNewsItems(string feedUrl)
        {
            List<ExternalNewsItem> items = new();

            try
            {
                using Stream stream = await _httpClient.GetStreamAsync(feedUrl);

                // copy content to memorty stream to use it later for caching
                using var memoryStream = new MemoryStream();
                await stream.CopyToAsync(memoryStream);

                // read rss feed
                memoryStream.Position = 0; // move to start before re-using it
                using XmlReader reader = XmlReader.Create(memoryStream);

                SyndicationFeed feed = SyndicationFeed.Load(reader);
                items = MapToExternalNewsItemList(feed);

                // cache the feed
                var cacheFilePath = GetCacheFilePath(feedUrl);
                using FileStream fileStream = File.Create(cacheFilePath);
                memoryStream.Position = 0; // move to start before re-using it
                await memoryStream.CopyToAsync(fileStream);
            }
            catch (Exception ex)
            {
                items = ReadNewsItemsFromCache(feedUrl);
            }

            return items;
        }

        private List<ExternalNewsItem> MapToExternalNewsItemList(SyndicationFeed feed)
        {
            return feed.Items.Select(item => new ExternalNewsItem()
                {
                    Title = item.Title?.Text ?? "-",
                    Description = item.Summary?.Text ?? "-",
                    Date = item.PublishDate,
                    Link = item.Links.FirstOrDefault()?.Uri.ToString(),
                    Image = item.ElementExtensions.ReadElementExtensions<string>("image", "").FirstOrDefault()
                }).ToList();
        }

        private string GetCacheFilePath(string feedUrl)
        {
            string cacheFolder = Path.Combine(AppContext.BaseDirectory, "FeedCache");

            // Ensure cache folder exists
            Directory.CreateDirectory(cacheFolder);

            string cacheFile = Path.Combine(cacheFolder, $"{feedUrl.ToSafeFileName()}.xml");

            return cacheFile;
        }
    }
}
