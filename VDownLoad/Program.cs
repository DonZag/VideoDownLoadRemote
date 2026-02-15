using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json;

namespace VDownLoad
{
    class SimpleVkDownloader
    {
        static async Task Main()
        {
            var token = "ваш_токен"; // До конца не понял как получить токен пользователя но тем не менее получил токен для группы (когда то создавал группу)
                                     //hnxpN7ZVQPiiyTRW0Ezs - защищенный ключ
                                     //ad874124ad874124ad87412490aeb9a091aad87ad874124c408b2060a8b584a48c96e26 - сервисный ключ
                                     // пробовал чз "защищенный ключ" и чз "ad874124ad874124ad87412490aeb9a091aad87ad874124c408b2060a8b584a48c96e26" выдает ошибку 
                                     //на обработке var response = await client.GetStringAsync(apiUrl);
            var ownerId = "169227367";//к примеру взял себя, хотя с этим ownerId не все так очевидно.
                                      //Пробовал тестить с другими видео которые у себя в разделе видео и не всегда выходил этот ID 169227367
            var videoId = "164800968";//и свое видео

            try
            {
                using (var client = new HttpClient())
                {
                    // 1. Получаем информацию о видео
                    var apiUrl = $"https://api.vk.com/method/video.get?" +
                                $"videos={ownerId}_{videoId}&" +
                                $"access_token={token}&" +
                                $"v=5.131";

                    var response = await client.GetStringAsync(apiUrl);
                    var json = JsonDocument.Parse(response);

                    // 2. Извлекаем ссылку из поля files
                    if (json.RootElement.TryGetProperty("response", out var responseElem) &&
                        responseElem.GetProperty("items").GetArrayLength() > 0)
                    {
                        var video = responseElem.GetProperty("items")[0];
                        var title = video.GetProperty("title").GetString();

                        if (video.TryGetProperty("files", out var files))
                        {
                            // Ищем лучшее качество
                            string[] qualities = { "mp4_1080", "mp4_720", "mp4_480", "mp4_360" };
                            string videoUrl = null;

                            foreach (var quality in qualities)
                            {
                                if (files.TryGetProperty(quality, out var urlElem))
                                {
                                    videoUrl = urlElem.GetString();
                                    Console.WriteLine($"Найдено качество: {quality}");
                                    break;
                                }
                            }

                            if (!string.IsNullOrEmpty(videoUrl))
                            {
                                // 3. Скачиваем видео асинхронно
                                Console.WriteLine($"Скачивание: {title}");

                                client.DefaultRequestHeaders.Add("Referer", "https://vk.com/");

                                // Получаем поток данных
                                using (var stream = await client.GetStreamAsync(videoUrl))
                                {
                                    var fileName = $"{SanitizeFileName(title)}.mp4";

                                    // Асинхронно сохраняем в файл
                                    using (var fileStream = new FileStream(fileName, FileMode.Create, FileAccess.Write, FileShare.None, 4096, true))
                                    {
                                        await stream.CopyToAsync(fileStream);
                                    }

                                    Console.WriteLine($"✅ Сохранено: {fileName}");
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
        }

        static string SanitizeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name;
        }
    }
}
