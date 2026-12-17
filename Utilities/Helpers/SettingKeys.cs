namespace Zapateria.Utilities.Helpers
{
    // Settings cədvəlindəki açarlar və standart dəyərləri
    public static class SettingKeys
    {
        public static readonly Dictionary<string, string> Defaults = new()
        {
            ["SiteName"] = "Zapatería",
            ["TopbarText"] = "Metro ərazilərinə pulsuz çatdırılma · 3 iş günü qaytarma · 24/7 dəstək",
            ["FooterText"] = "Avropa istehsalı premium idman və klassik ayaqqabılar. Cada paso, una historia.",
            ["WhatsAppNumber"] = "994554423293",
            ["Phone"] = "055 442 32 93",
            ["Email"] = "info@zapateriaonline.az",
            ["WorkingHours"] = "24/7 — həftənin 7 günü",
            ["FacebookUrl"] = "",
            ["YoutubeUrl"] = "",
            ["InstagramText"] = "",
            ["PromoEyebrow"] = "Yeni il 2027",
            ["PromoTitle"] = "Yeni il endirimləri başladı",
            ["PromoText"] = "Seçilmiş modellərdə xüsusi qiymətlər. Ölçünüz bitməmiş seçiminizi edin.",
            ["PromoButtonText"] = "Endirimlərə bax",
            ["PromoButtonUrl"] = "/shop?sale=1",
            ["MetaTitle"] = "Zapatería — Avropa istehsalı premium ayaqqabılar",
            ["MetaDescription"] = "Kişi və qadın üçün idman və klassik ayaqqabılar. 100% Avropa istehsalı, metro ərazilərinə pulsuz çatdırılma, 3 iş günü qaytarma.",
            ["ValuesTitle"] = "Dəyərlərimiz",
            // Sifariş: çatdırılma haqqı (₼, 0 = pulsuz) və checkout səhifəsindəki qeyd
            ["DeliveryFee"] = "0",
            ["DeliveryNote"] = "Metro ərazilərinə çatdırılma pulsuzdur. Operator sifarişi təsdiqləmək üçün sizinlə əlaqə saxlayacaq.",
            // Haqqımızda səhifəsi (boş sahələr səhifədə göstərilmir)
            ["AboutTitle"] = "Cada paso, una historia.",
            ["AboutText"] = "Zapatería Azərbaycana Avropanın ən yaxşı ayaqqabı emalatxanalarının keyfiyyətini gətirmək məqsədilə yaradılıb. Kolleksiyamızdakı hər cüt Avropada istehsal olunur və şəxsən seçilir.",
            ["AboutFoundedYear"] = "",
            ["AboutFounder"] = "",
            ["AboutQuote"] = "",
            ["AboutQuoteAuthor"] = "",
        };
    }
}
