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
            // Ana səhifə "Niyə biz" bölməsi (ilk 3 başlıq məhsul səhifəsində də göstərilir; boş başlıq gizlənir)
            ["Why1Title"] = "Avropa istehsalı",
            ["Why1Text"] = "İtaliya, İspaniya, Portuqaliya, Almaniya, Fransa və Danimarka emalatxanalarından.",
            ["Why2Title"] = "Pulsuz metro çatdırılma",
            ["Why2Text"] = "Metro ərazilərinə pulsuz, digər ünvanlara sərfəli qiymətlə.",
            ["Why3Title"] = "3 iş günü qaytarma",
            ["Why3Text"] = "Keyfiyyətsizlik aşkarlanarsa, 3 iş günü ərzində qaytarılır.",
            ["Why4Title"] = "24/7 dəstək",
            ["Why4Text"] = "WhatsApp və telefonla günün istənilən saatı.",
            // Hüquqi səhifələr: boş olanda standart mətn göstərilir
            ["PrivacyText"] = "",
            ["TermsText"] = "",
        };
    }
}
