using System;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TestAI.Properties;

namespace TestAI
{
    public partial class MainWindow : Window
    {
        private const string GeminiApiUrl = "https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash-latest:generateContent?key=";
        private static readonly HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

        public MainWindow()
        {
            InitializeComponent();
            LoadSettings();
        }

        private void LoadSettings()
        {
            txtApiKey.Password = Settings.Default.ApiKey;
        }

        private async void BtnSend_Click(object sender, RoutedEventArgs e)
        {
            string query = txtQuery.Text.Trim();
            if (string.IsNullOrEmpty(query))
            {
                ShowError("Поле запроса не может быть пустым.");
                return;
            }

            string apiKey = txtApiKey.Password.Trim();
            if (string.IsNullOrEmpty(apiKey))
            {
                ShowError("API ключ не указан. Введите его в поле выше.");
                return;
            }

            SetLoadingState(true);

            try
            {
                string result = await AskGeminiAsync(query, apiKey);
                txtResult.Text = result;
                btnCopy.Visibility = string.IsNullOrEmpty(result) ? Visibility.Collapsed : Visibility.Visible;
            }
            catch (Exception ex)
            {
                ShowError($"Произошла критическая ошибка: {ex.Message}");
            }
            finally
            {
                SetLoadingState(false);
            }
        }

        private async Task<string> AskGeminiAsync(string query, string apiKey)
        {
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

                HttpResponseMessage response = await client.PostAsync(GeminiApiUrl + apiKey, content);
                string jsonResponse = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return $"Ошибка ответа от сервера API (Код: {response.StatusCode}).\n\nПроверьте правильность API ключа и ваше интернет-соединение.\n\nОтвет сервера:\n{jsonResponse}";
                }

                var parsedResponse = JObject.Parse(jsonResponse);
                var candidate = parsedResponse["candidates"]?.FirstOrDefault();
                if (candidate != null)
                {
                    var responseText = candidate["content"]?["parts"]?.FirstOrDefault()?["text"]?.ToString();
                    return responseText ?? "Не удалось извлечь текст из ответа.";
                }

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

        private void SetLoadingState(bool isLoading)
        {
            loadingIndicator.Visibility = isLoading ? Visibility.Visible : Visibility.Collapsed;
            btnSend.IsEnabled = !isLoading;
            txtQuery.IsEnabled = !isLoading;
            txtApiKey.IsEnabled = !isLoading;
        }

        private void ShowError(string message)
        {
            txtResult.Text = $"Ошибка: {message}";
            btnCopy.Visibility = Visibility.Collapsed;
        }

        private void TxtApiKey_PasswordChanged(object sender, RoutedEventArgs e)
        {
            Settings.Default.ApiKey = txtApiKey.Password;
            Settings.Default.Save();
        }

        private void BtnCopy_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(txtResult.Text))
            {
                Clipboard.SetText(txtResult.Text);
            }
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            txtQuery.Clear();
            txtResult.Text = "";
            btnCopy.Visibility = Visibility.Collapsed;
        }

        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                this.DragMove();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}

