using System.Net.Http;
using Newtonsoft.Json.Linq;
using System.Collections.ObjectModel;
using Microsoft.Maui.Storage;
using System.Globalization;

namespace MauiApp5;

public partial class MainPage : ContentPage
{
    private string apiKey = "46EN4BMBBUFBBEGC6ZKGLCUED";

    public ObservableCollection<string> Cities { get; set; } = new();

    public MainPage()
    {
        InitializeComponent();
        LoadCities();
        BindingContext = this;
    }

    public class ForecastDay
    {
        public string DayName { get; set; }
        public string TempRange { get; set; }
        public string Icon { get; set; }
    }

    private void LoadCities()
    {
        var saved = Preferences.Get("SavedCities", "");

        if (!string.IsNullOrEmpty(saved))
        {
            foreach (var city in saved.Split('|'))
                Cities.Add(city);
        }
        else
        {
            Cities.Add("Москва");
            Cities.Add("Лондон");
            Cities.Add("Париж");
            Cities.Add("Берлин");
        }
    }

    private void SaveCities()
    {
        Preferences.Set("SavedCities", string.Join("|", Cities));
    }

    private void OnCityEntered(object sender, EventArgs e)
    {
        string newCity = manualCityEntry.Text?.Trim();

        if (!string.IsNullOrEmpty(newCity) && !Cities.Contains(newCity))
        {
            Cities.Add(newCity);
            SaveCities();
            cityPicker.SelectedItem = newCity;
        }

        manualCityEntry.Text = "";
    }

    private async void OnGetForecastClicked(object sender, EventArgs e)
    {
        string city = manualCityEntry.Text?.Trim();

        if (string.IsNullOrEmpty(city))
            city = cityPicker.SelectedItem?.ToString();

        if (string.IsNullOrEmpty(city))
        {
            await DisplayAlert("Ошибка", "Выберите город!", "ОК");
            return;
        }

        if (!Cities.Contains(city))
        {
            Cities.Add(city);
            SaveCities();
        }

        string url =
            $"https://weather.visualcrossing.com/VisualCrossingWebServices/rest/services/timeline/{city}?unitGroup=metric&include=days,current&key={apiKey}&contentType=json";

        using var client = new HttpClient();

        var response = await client.GetAsync(url);
        var json = await response.Content.ReadAsStringAsync();
        var data = JObject.Parse(json);

        cityLabel.Text = city;

        var current = data["currentConditions"];
        double currentTemp = current["temp"]?.ToObject<double>() ?? 0;
        string condition = current["conditions"]?.ToString();

        currentTempLabel.Text = $"{Math.Round(currentTemp)}°";
        currentConditionLabel.Text = condition;

        var today = data["days"][0];
        double tMax = today["tempmax"]?.ToObject<double>() ?? 0;
        double tMin = today["tempmin"]?.ToObject<double>() ?? 0;

        minMaxTodayLabel.Text = $"Мин {Math.Round(tMin)}°  Макс {Math.Round(tMax)}°";

        var forecastList = new List<ForecastDay>();

        for (int i = 0; i < 5; i++)
        {
            var day = data["days"][i];

            DateTime date = DateTime.Parse(day["datetime"].ToString());

            string dayName = i == 0
                ? "Сегодня"
                : date.ToString("ddd", new CultureInfo("ru-RU"));

            double max = day["tempmax"]?.ToObject<double>() ?? 0;
            double min = day["tempmin"]?.ToObject<double>() ?? 0;

            forecastList.Add(new ForecastDay
            {
                DayName = dayName,
                TempRange = $"{Math.Round(min)}° / {Math.Round(max)}°",
                Icon = GetWeatherIcon(day["conditions"]?.ToString())
            });
        }

        forecastCollectionView.ItemsSource = forecastList;
    }

    private string GetWeatherIcon(string conditions)
    {
        conditions = conditions?.ToLower() ?? "";

        if (conditions.Contains("sun")) return "sun.png";
        if (conditions.Contains("cloud")) return "cloud.png";
        if (conditions.Contains("rain")) return "rain.png";
        if (conditions.Contains("snow")) return "snow.png";

        return "weather.png";
    }
}