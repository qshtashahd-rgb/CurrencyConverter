using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace CurrencyConverter
{
    // 1. نموذج بيانات ملف JSON (Encapsulation)
    public class ExchangeRateData
    {
        public string date { get; set; } = string.Empty;
        public string @base { get; set; } = "USD";
        public Dictionary<string, decimal> rates { get; set; } = new Dictionary<string, decimal>();
    }

    // 2. واجهة برمجية (Interface) لخدمة الأسعار - تطبق مبدأ Abstraction
    public interface ICurrencyService
    {
        SortedList<DateTime, ExchangeRateData> Archive { get; }
        void LoadFromFolder(string folderPath);
        void ImportFile(string filePath);
        decimal Convert(decimal amount, string fromCurrency, string toCurrency, DateTime date);
        DateTime? GetLatestDate();
        List<(string From, string To)> Favorites { get; }
        bool AddFavorite(string fromCurrency, string toCurrency);
        void RemoveFavorite(string fromCurrency, string toCurrency);
        void ClearFavorites();
    }

    // 3. كلاس الخدمة الرئيسي (يُنفذ الواجهة ICurrencyService)
    public class CurrencyService : ICurrencyService
    {
        // SortedList لترتيب الأرشيف الزمني تلقائياً حسب التاريخ
        public SortedList<DateTime, ExchangeRateData> Archive { get; } = new SortedList<DateTime, ExchangeRateData>();

        // List<Tuple> لحفظ المفضلة مؤقتاً في الذاكرة فقط طوال الجلسة
        public List<(string From, string To)> Favorites { get; } = new List<(string From, string To)>();

        // قاموس بأسماء العملات بالعربية لعرضها في الجدول
        public static readonly Dictionary<string, string> CurrencyNames = new Dictionary<string, string>
        {
            { "USD", "الدولار الأمريكي" },
            { "ILS", "الشيكل الإسرائيلي" },
            { "JOD", "الدينار الأردني" },
            { "EGP", "الجنيه المصري" },
            { "SAR", "الريال السعودي" },
            { "AED", "الدرهم الإماراتي" },
            { "KWD", "الدينار الكويتي" },
            { "QAR", "الريال القطري" },
            { "BHD", "الدينار البحريني" },
            { "OMR", "الريال العماني" },
            { "TRY", "الليرة التركية" }
        };

        public static string GetCurrencyName(string code)
        {
            return CurrencyNames.TryGetValue(code, out string name) ? name : code;
        }

        public void LoadFromFolder(string folderPath)
        {
            if (!Directory.Exists(folderPath)) return;

            foreach (string file in Directory.GetFiles(folderPath, "*.json"))
            {
                try
                {
                    ImportFile(file);
                }
                catch
                {
                    // تجاهل الملفات التالفة أثناء التحميل التلقائي
                }
            }
        }

        public void ImportFile(string filePath)
        {
            string json = File.ReadAllText(filePath);
            var data = JsonSerializer.Deserialize<ExchangeRateData>(json);

            if (data == null || string.IsNullOrWhiteSpace(data.date) || data.rates == null)
                throw new Exception("تنسيق ملف JSON غير صالح.");

            if (!DateTime.TryParseExact(data.date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime parsedDate))
                throw new Exception($"التاريخ غير صالح في الملف: {data.date}");

            if (!data.rates.ContainsKey("USD") || data.rates["USD"] != 1.0m)
                throw new Exception("يجب أن يحتوي الملف على عملة USD بسعر 1.0.");

            if (data.rates.Any(r => r.Value <= 0))
                throw new Exception("يجب أن تكون جميع أسعار الصرف أرقاماً موجبة.");

            Archive[parsedDate] = data;
        }

        public DateTime? GetLatestDate()
        {
            return Archive.Count > 0 ? Archive.Keys.Last() : (DateTime?)null;
        }

        // معادلة التحويل باستخدام decimal للدقة المالية
        public decimal Convert(decimal amount, string fromCurrency, string toCurrency, DateTime date)
        {
            if (!Archive.ContainsKey(date))
                throw new Exception("لا توجد بيانات لهذا التاريخ.");

            var rates = Archive[date].rates;
            if (!rates.ContainsKey(fromCurrency) || !rates.ContainsKey(toCurrency))
                throw new Exception("إحدى العملات المختارة غير متوفرة في هذا التاريخ.");

            decimal fromRate = rates[fromCurrency];
            decimal toRate = rates[toCurrency];

            return amount * (toRate / fromRate);
        }

        public bool AddFavorite(string fromCurrency, string toCurrency)
        {
            // منع التكرار
            if (Favorites.Any(f => f.From == fromCurrency && f.To == toCurrency))
                return false;

            Favorites.Add((fromCurrency, toCurrency));
            return true;
        }

        public void RemoveFavorite(string fromCurrency, string toCurrency)
        {
            Favorites.RemoveAll(f => f.From == fromCurrency && f.To == toCurrency);
        }

        public void ClearFavorites()
        {
            Favorites.Clear();
        }
    }
}