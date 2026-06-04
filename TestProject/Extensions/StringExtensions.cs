namespace TestProject.Extensions
{
    public static class StringExtensions
    {
        public static string ToSafeFileName(this string url)
        {
            foreach (var c in Path.GetInvalidFileNameChars())
            {
                url = url.Replace(c, '_');
            }

            return url;
        }
    }
}
