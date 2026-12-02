

using ApiGigaChatImage.Models;
using ApiGigaChatImage.Models.Response;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace APIGigaChatImage
{
    class Program
    {
        static string ClientId = "01a22c8d-ba65-7c23-98eb-08d8d5824c93";
        static string AuthorizationKey = "MDFhMjJjOGQtYmE2NS03YzIzLTk4ZWItMDhkOGQ1ODI0YzkzOjc0MjJkNGE3LTJiZTAtNDVjMC1iM2NjLWNkYjY1YWZkNTEwOQ==";

        static async Task Main(string[] args)
        {
            string Token = await GetToken(ClientId, AuthorizationKey);
            Console.WriteLine("Введите промпт: ");
            string prompt = Console.ReadLine();
            string fileId = await GenerateImage(Token, prompt);
            if (!string.IsNullOrEmpty(fileId))
            {
                // 3. Скачиваем изображение по ID
                byte[] imageData = await DownloadImage(Token, fileId);

                if (imageData != null)
                {
                    // 4. Сохраняем на диск
                    await File.WriteAllBytesAsync("image.jpg", imageData);
                    Console.WriteLine("Изображение успешно сохранено!");
                }
            }
        }

        public static async Task<string> GetToken(string rqUID, string bearer)
        {
            string ReturnToken = null;
            string url = "https://ngw.devices.sberbank.ru:9443/api/v2/oauth";

            using (HttpClientHandler Handler = new HttpClientHandler())
            {
                Handler.ServerCertificateCustomValidationCallback = (message, cert, chain, sslPolicyErrors) => true;

                using (HttpClient Client = new HttpClient(Handler))
                {
                    HttpRequestMessage Request = new HttpRequestMessage(HttpMethod.Post, url);

                    Request.Headers.Add("Accept", "application/json");
                    Request.Headers.Add("RqUID", rqUID);
                    Request.Headers.Add("Authorization", $"Bearer {bearer}");

                    var Data = new List<KeyValuePair<string, string>>
                    {
                        new KeyValuePair<string, string>("scope", "GIGACHAT_API_PERS")
                    };
                    Request.Content = new FormUrlEncodedContent(Data);
                    HttpResponseMessage Response = await Client.SendAsync(Request);

                    if (Response.IsSuccessStatusCode)
                    {
                        string ResponseContent = await Response.Content.ReadAsStringAsync();
                        ResponseToken Token = JsonConvert.DeserializeObject<ResponseToken>(ResponseContent);
                        ReturnToken = Token.access_token;
                    }
                }
            }
            return ReturnToken;
        }

        public static async Task<string> GenerateImage(string token, string prompt)
        {
            string fileId = null;
            string url = "https://gigachat.devices.sberbank.ru/api/v1/chat/completions";

            using (HttpClientHandler Handler = new HttpClientHandler())
            {
                Handler.ServerCertificateCustomValidationCallback = (message, cert, chain, sslPolicyErrors) => true;

                using (HttpClient Client = new HttpClient(Handler))
                {
                    Client.Timeout = TimeSpan.FromMinutes(15);
                    HttpRequestMessage Request = new HttpRequestMessage(HttpMethod.Post, url);
                    Request.Headers.Add("Accept", "application/json");
                    Request.Headers.Add("Authorization", $"Bearer {token}");

                    // Формируем тело запроса по аналогии с вашим методом GetAnswer
                    var DataRequest = new
                    {
                        model = "GigaChat",
                        function_call = "auto", // Обязательный параметр для вызова генерации изображений
                        messages = new List<Request.Message>()
                {
                    new Request.Message()
                    {
                        role = "system",
                        content = "Ты — Василий Кандинский"
                    },
                    new Request.Message()
                    {
                        role = "user",
                        content = prompt
                    }
                }
                    };

                    string JsonContent = JsonConvert.SerializeObject(DataRequest);
                    Request.Content = new StringContent(JsonContent, Encoding.UTF8, "application/json");

                    HttpResponseMessage Response = await Client.SendAsync(Request);

                    if (Response.IsSuccessStatusCode)
                    {
                        string ResponseContent = await Response.Content.ReadAsStringAsync();
                        ResponseMessage responseMessage = JsonConvert.DeserializeObject<ResponseMessage>(ResponseContent);

                        // Получаем текст ответа, содержащий тег <img src="ID_ФАЙЛА" ... />
                        string content = responseMessage?.choices?[0]?.message?.content;

                        if (!string.IsNullOrEmpty(content))
                        {
                            // Извлекаем идентификатор изображения из атрибута src
                            Match match = Regex.Match(content, "src=\"([^\"]+)\"");
                            if (match.Success)
                            {
                                fileId = match.Groups[1].Value;
                            }
                        }
                    }
                }
            }
            return fileId;
        }

        public static async Task<byte[]> DownloadImage(string token, string fileId)
        {
            byte[] imageBytes = null;
            string url = $"https://gigachat.devices.sberbank.ru/api/v1/files/{fileId}/content";

            using (HttpClientHandler Handler = new HttpClientHandler())
            {
                Handler.ServerCertificateCustomValidationCallback = (message, cert, chain, sslPolicyErrors) => true;

                using (HttpClient Client = new HttpClient(Handler))
                {
                    HttpRequestMessage Request = new HttpRequestMessage(HttpMethod.Get, url);
                    Request.Headers.Add("Accept", "application/jpg");
                    Request.Headers.Add("Authorization", $"Bearer {token}");

                    HttpResponseMessage Response = await Client.SendAsync(Request);

                    if (Response.IsSuccessStatusCode)
                    {
                        // Считываем бинарные данные изображения
                        imageBytes = await Response.Content.ReadAsByteArrayAsync();
                    }
                }
            }
            return imageBytes;
        }
    }
}
