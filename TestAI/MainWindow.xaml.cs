using System;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input; // <-- ДОБАВЛЕНО: для обработки событий мыши
// Требуется установить NuGet пакет Newtonsoft.Json
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace TestAI
{
    public partial class MainWindow : Window
    {
        // ВАЖНО: Вставьте сюда ваш API ключ, полученный в Google AI Studio
        private const string ApiKey = "АПИ";
        private const string GeminiApiUrl = "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash-preview-05-20:generateContent?key=";

        // Создаем один статический экземпляр HttpClient
        private static readonly HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

        public MainWindow()
        {
            InitializeComponent();
        }

        private async void BtnSend_Click(object sender, RoutedEventArgs e)
        {
            string query = txtQuery.Text.Trim();
            if (string.IsNullOrEmpty(query))
            {
                txtResult.Text = "Ошибка: Поле запроса не может быть пустым.";
                return;
            }

            // Блокируем кнопку и поле ввода на время запроса
            btnSend.IsEnabled = false;
            txtQuery.IsEnabled = false;
            txtResult.Text = "Обращаюсь к искусственному интеллекту...";

            try
            {
                string result = await AskGeminiAsync(query);
                txtResult.Text = result;
            }
            catch (Exception ex)
            {
                txtResult.Text = $"Произошла критическая ошибка: {ex.Message}";
            }
            finally
            {
                // Разблокируем кнопку и поле ввода
                btnSend.IsEnabled = true;
                txtQuery.IsEnabled = true;
            }
        }

        private async Task<string> AskGeminiAsync(string query)
        {
            if (ApiKey.StartsWith("YOUR_") || string.IsNullOrEmpty(ApiKey))
            {
                return "Ошибка: API ключ не установлен.\n\nПожалуйста, получите ваш личный ключ по инструкции и вставьте его в код.";
            }

            try
            {
                var payload = new
                {
                    contents = new[]
                    {
                        new { parts = new[] { new { text = query } } }
                    }
                };

                string jsonPayload = JsonConvert.SerializeObject(payload);
                var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                HttpResponseMessage response = await client.PostAsync(GeminiApiUrl + ApiKey, content);
                string jsonResponse = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return $"Ошибка ответа от сервера API (Код: {response.StatusCode}).\n\nПроверьте правильность API ключа и ваше интернет-соединение.\n\nОтвет сервера:\n{jsonResponse}";
                }

                // Динамический парсинг ответа с помощью Newtonsoft.Json
                var parsedResponse = JObject.Parse(jsonResponse);

                var candidate = parsedResponse["candidates"]?.FirstOrDefault();
                if (candidate != null)
                {
                    var responseText = candidate["content"]?["parts"]?.FirstOrDefault()?["text"]?.ToString();
                    return responseText ?? "Не удалось извлечь текст из ответа.";
                }

                // Обработка блокировки запроса
                var blockReason = parsedResponse["promptFeedback"]?["blockReason"]?.ToString();
                if (!string.IsNullOrEmpty(blockReason))
                {
                    return $"Ваш запрос был заблокирован системой безопасности. Причина: {blockReason}";
                }

                return "Получен неожиданный формат ответа от ИИ.";
            }
            catch (TaskCanceledException)
            {
                return "Ошибка: Превышено время ожидания ответа от сервера. Проверьте ваше интернет-соединение.";
            }
            catch (Exception ex)
            {
                return $"Произошла сетевая ошибка или ошибка при обработке запроса: {ex.Message}";
            }
        }

        // <-- НОВЫЙ КОД НАЧИНАЕТСЯ ЗДЕСЬ -->

        // Метод для перетаскивания окна
        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                this.DragMove();
        }

        // Метод для кнопки закрытия
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}

