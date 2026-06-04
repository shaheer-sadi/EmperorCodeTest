using System.Diagnostics;
using System.ServiceModel.Syndication;
using System.Xml;
using TestProject.Models;
using static Umbraco.Cms.Core.Constants.HttpContext;

namespace TestProject.Services
{
    public class ExternalNewsService
    {
        private readonly IHostEnvironment _hostEnvironment;
        private readonly HttpClient _httpClient;

        public ExternalNewsService(IHostEnvironment hostEnvironment, HttpClient httpClient)
        {
            _hostEnvironment = hostEnvironment;
            _httpClient = httpClient;
        }
        public async Task<List<ExternalNewsItem>> FetchNewsItems(string feedUrl)
        {
            List<ExternalNewsItem> items = new();

            try
            {
                using Stream stream = await _httpClient.GetStreamAsync(feedUrl);
                using XmlReader reader = XmlReader.Create(stream);

                SyndicationFeed feed = SyndicationFeed.Load(reader);

                items = feed.Items.Select(item => new ExternalNewsItem()
                {
                    Title = item.Title?.Text ?? "-",
                    Description = item.Summary?.Text ?? "-",
                    Date = item.PublishDate,
                    Link = item.Links.FirstOrDefault()?.Uri.ToString(),
                    Image = item.ElementExtensions.ReadElementExtensions<string>("image", "").FirstOrDefault()
                }).ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error reading the RSS feed: {ex.Message}");
            }

            return items;
        }
    }
}
