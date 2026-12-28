namespace GlutenSizTakip.Business.Servisler;

/// <summary>
/// Çölyak kartının bir dildeki yazıları. Kart tasarımı bütün dillerde aynıdır, yalnızca bu metinler değişir;
/// yeni bir dil eklemek için <see cref="Diller"/> listesine bir kayıt eklemek yeterlidir.
/// </summary>
public record KartMetni(
    string Dil,
    string Baslik,
    string Aciklama,
    string YiyememBasligi,
    string Yiyemem,
    string YiyebilirimBasligi,
    string Yiyebilirim,
    string Rica,
    string Tesekkur)
{
    public static IReadOnlyList<KartMetni> Diller { get; } =
    [
        new("Türkçe",
            "ÇÖLYAK HASTASIYIM",
            "Gluten içeren hiçbir şey yiyemem. Çok az miktarı bile beni hasta eder.",
            "Yiyemem",
            "Buğday, arpa, çavdar, yulaf ve bunlardan yapılan her şey: un, ekmek, makarna, irmik, galeta unu, bira, soya sosu",
            "Yiyebilirim",
            "Pirinç, mısır, patates, sebze, meyve, bakliyat; unsuz ve sossuz pişmiş et, balık ve yumurta",
            "Lütfen yemeğimi temiz tava, bıçak ve tabakla hazırlayın. Unlu yiyeceklerin kızartıldığı yağı kullanmayın.",
            "Yardımınız için teşekkür ederim!"),

        new("English",
            "I HAVE COELIAC DISEASE",
            "I cannot eat anything that contains gluten. Even a tiny amount makes me ill.",
            "I cannot eat",
            "Wheat, barley, rye, oats and anything made from them: flour, bread, pasta, semolina, breadcrumbs, beer, soy sauce",
            "I can eat",
            "Rice, corn, potatoes, vegetables, fruit, pulses; meat, fish and eggs cooked without flour or sauce",
            "Please prepare my food with a clean pan, knife and plate. Do not use oil in which floured food has been fried.",
            "Thank you for your help!"),

        new("Deutsch",
            "ICH HABE ZÖLIAKIE",
            "Ich darf nichts essen, was Gluten enthält. Schon kleinste Mengen machen mich krank.",
            "Ich darf nicht essen",
            "Weizen, Gerste, Roggen, Hafer und alles daraus: Mehl, Brot, Nudeln, Grieß, Paniermehl, Bier, Sojasoße",
            "Ich darf essen",
            "Reis, Mais, Kartoffeln, Gemüse, Obst, Hülsenfrüchte; Fleisch, Fisch und Eier ohne Mehl und Soße",
            "Bitte bereiten Sie mein Essen mit sauberer Pfanne, sauberem Messer und sauberem Teller zu. Verwenden Sie kein Öl, in dem Mehlhaltiges frittiert wurde.",
            "Vielen Dank für Ihre Hilfe!"),

        new("Français",
            "J'AI LA MALADIE CŒLIAQUE",
            "Je ne peux rien manger qui contienne du gluten. Même une très petite quantité me rend malade.",
            "Je ne peux pas manger",
            "Blé, orge, seigle, avoine et tout ce qui en contient : farine, pain, pâtes, semoule, chapelure, bière, sauce soja",
            "Je peux manger",
            "Riz, maïs, pommes de terre, légumes, fruits, légumineuses ; viande, poisson et œufs cuits sans farine ni sauce",
            "Merci de préparer mon repas avec une poêle, un couteau et une assiette propres. N'utilisez pas d'huile ayant servi à frire des aliments farinés.",
            "Merci beaucoup pour votre aide !"),

        new("Español",
            "TENGO ENFERMEDAD CELÍACA",
            "No puedo comer nada que contenga gluten. Incluso una cantidad mínima me enferma.",
            "No puedo comer",
            "Trigo, cebada, centeno, avena y todo lo que se hace con ellos: harina, pan, pasta, sémola, pan rallado, cerveza, salsa de soja",
            "Puedo comer",
            "Arroz, maíz, patatas, verduras, fruta, legumbres; carne, pescado y huevos cocinados sin harina ni salsa",
            "Por favor, preparen mi comida con sartén, cuchillo y plato limpios. No usen aceite en el que se hayan frito alimentos con harina.",
            "¡Muchas gracias por su ayuda!")
    ];
}
