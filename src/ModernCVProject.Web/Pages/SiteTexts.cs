using ModernCVProject.Domain;

namespace ModernCVProject.Web.Pages;

/// <summary>Sitenin sabit metinleri. İçerik metinleri veritabanından gelir.</summary>
public sealed class SiteTexts
{
    public required string Language { get; init; }
    public required string Path { get; init; }
    /// <summary>Dilin kendi dilindeki adı, dil seçicide görünür.</summary>
    public required string OwnName { get; init; }
    /// <summary>Arapça sağdan sola yazılır.</summary>
    public string Direction { get; init; } = "ltr";
    public string Comma { get; init; } = ", ";
    public required string ChooseLanguage { get; init; }
    public required string Owner { get; init; }
    /// <summary>Telif satırının sonu, "© yıl ad" kısmından sonra gelir.</summary>
    public required string Rights { get; init; }
    public required string Title { get; init; }
    public required string Projects { get; init; }
    public required string Experience { get; init; }
    public required string Skills { get; init; }
    public required string Contact { get; init; }
    public required string Menu { get; init; }
    public required string Skip { get; init; }
    public required string Greeting { get; init; }
    public required string OpenToWork { get; init; }
    public required string Write { get; init; }
    public required string ViewCv { get; init; }
    public required string DownloadCv { get; init; }
    public required string CvPages { get; init; }
    public required string All { get; init; }
    public required string Details { get; init; }
    public required string Visit { get; init; }
    public required string Close { get; init; }
    public required string WhatIDid { get; init; }
    public required string Technologies { get; init; }
    public required string Education { get; init; }
    public required string Certificates { get; init; }
    public required string Languages { get; init; }
    public required string Present { get; init; }
    public required string NoProjects { get; init; }
    public required string ContactTitle { get; init; }
    public required string ContactText { get; init; }
    public required string Name { get; init; }
    public required string Email { get; init; }
    public required string Subject { get; init; }
    public required string Message { get; init; }
    public required string Send { get; init; }
    public required string CopyEmail { get; init; }
    public required string PrivacyPath { get; init; }
    public required string Privacy { get; init; }
    public required string PrivacyNote { get; init; }
    public required string CaptchaNote { get; init; }
    public required string CaptchaLabel { get; init; }
    public required string BackToForm { get; init; }
    public required string Home { get; init; }
    public required string Top { get; init; }
    public required string SceneLabel { get; init; }
    public required string[] Steps { get; init; }
    public required IReadOnlyDictionary<ProjectCategory, string> Categories { get; init; }

    /// <summary>site.js dosyasının kullandığı metinler.</summary>
    public required IReadOnlyDictionary<string, string> Script { get; init; }

    /// <summary>assistant.js dosyasının kullandığı metinler. Hazır sorular panelden gelir.</summary>
    public required IReadOnlyDictionary<string, string> Assistant { get; init; }

    public static SiteTexts For(string? language) => Every.FirstOrDefault(t => t.Language == language) ?? Tr;

    private static readonly SiteTexts Tr = new()
    {
        Language = "tr", Path = "/", OwnName = "Türkçe", ChooseLanguage = "Dil seçimi", Owner = "Suphi Bayrak, Bursa, Türkiye", Rights = "Tüm hakları saklıdır.",
        Title = "Suphi Bayrak | Senior Software Engineer, .NET",
        Projects = "Projeler", Experience = "Deneyim", Skills = "Yetkinlikler", Contact = "İletişim",
        Menu = "Menü", Skip = "İçeriğe geç", Greeting = "Merhaba, ben Suphi Bayrak", OpenToWork = "Yeni pozisyonlara açık",
        Write = "Mesaj gönder", ViewCv = "CV görüntüle", DownloadCv = "PDF indir", CvPages = "Suphi Bayrak özgeçmişi",
        All = "Hepsi", Details = "Detayları gör", Visit = "Siteyi aç", Close = "Kapat", WhatIDid = "Neler yaptım", Technologies = "Teknolojiler",
        Education = "Eğitim", Certificates = "Sertifikalar", Languages = "Diller", Present = "devam ediyor",
        NoProjects = "Projeler yakında burada olacak.",
        ContactTitle = "Birlikte çalışalım", ContactText = "Projeniz veya açık pozisyonunuz hakkında yazın. Mesajınız doğrudan bana ulaşır.",
        Name = "Adınız", Email = "E-posta", Subject = "Konu", Message = "Mesajınız", Send = "Gönder",
        PrivacyPath = "/gizlilik", Privacy = "Kişisel verilerin korunması", BackToForm = "İletişim formuna dön", Home = "Ana sayfa",
        CaptchaNote = "Formu doldurmaya başladığınızda burada Google reCAPTCHA kutusu açılır.",
        CaptchaLabel = "Robot doğrulaması",
        PrivacyNote = "Adınızı, e-postanızı ve mesajınızı size yanıt vermek için kaydederim. Ayrıntılar:",
        CopyEmail = "E-postayı kopyala", Top = "Başa dön",
        SceneLabel = "Dağ yolu: fikirden tasarıma, geliştirmeye ve zirvedeki yayına", Steps = ["Fikir", "Tasarım", "Geliştirme", "Yayın"],
        Categories = new Dictionary<ProjectCategory, string>
        {
            [ProjectCategory.Enterprise] = "Kurumsal", [ProjectCategory.ECommerce] = "E-ticaret",
            [ProjectCategory.Healthcare] = "Sağlık", [ProjectCategory.Personal] = "Kişisel",
        },
        Script = new Dictionary<string, string>
        {
            ["required"] = "Bu alan gerekli.", ["badMail"] = "Geçerli bir e-posta yazın, örneğin ad@firma.com.",
            ["short"] = "Mesaj en az 20 karakter olmalı.", ["send"] = "Gönder", ["sending"] = "Gönderiliyor",
            ["fail"] = "Mesaj gönderilemedi. Yazdıklarınız duruyor, yeniden deneyin.",
            ["tooMany"] = "Kısa sürede çok fazla mesaj gönderildi. Birkaç dakika sonra yeniden deneyin.",
            ["robot"] = "“Ben robot değilim” kutusunu işaretleyin.",
            ["noCaptcha"] = "Doğrulama kutusu açılamadı. Bağlantınızı kontrol edip yeniden deneyin veya bana e-posta yazın.",
            ["sentTitle"] = "Mesajınız ulaştı", ["sentText"] = "En kısa sürede yanıtlayacağım.", ["again"] = "Yeni mesaj yaz",
            ["copied"] = "E-posta kopyalandı", ["noCopy"] = "Kopyalanamadı, adresi elle seçin.",
            ["stop"] = "Hareketi durdur", ["play"] = "Hareketi başlat",
        },
        Assistant = new Dictionary<string, string>
        {
            ["open"] = "Kariyerimi AI'a sorun",
            ["close"] = "Sohbeti kapat",
            ["restart"] = "Sohbeti yeniden başlat",
            ["about"] = "CV’ye dayalı yanıtlar",
            ["hello"] = "Merhaba! Ben **AI Career Assistant**. Suphi Bayrak’ın profesyonel deneyimi, teknik yetkinlikleri, projeleri ve kariyer geçmişi hakkında merak ettiğiniz soruları yanıtlayabilirim.\n\nBana dilediğiniz soruyu sorabilirsiniz.",
            ["more"] = "Diğer sorular",
            ["next"] = "Bunları da sorabilirsiniz",
            ["think"] = "Yanıt hazırlanıyor",
            ["field"] = "Sorunuz",
            ["hint"] = "Sorunuzu yazın",
            ["send"] = "Gönder",
            ["small"] = "Yanıtları yapay zekâ verir. Kişisel bilgi yazmayın.",
            ["cleared"] = "Sohbet temizlendi.",
            ["undo"] = "Geri al",
            ["retry"] = "Yeniden dene",
            ["long"] = "Soru en fazla {0} karakter olabilir.",
            ["network"] = "Yanıt alınamadı. Biraz sonra yeniden deneyin.",
            ["limit"] = "Kısa sürede çok fazla soru soruldu. Birkaç dakika sonra yeniden deneyin.",
            ["deneyim"] = "Deneyim bölümünde gör",
            ["projeler"] = "Projelerde gör",
            ["yetkinlikler"] = "Yetkinliklerde gör",
            ["iletisim"] = "Suphi Bayrak’a yazın",
            ["write"] = "Mesaj gönder",
            ["subject"] = "CV asistanındaki sorum",
            ["draft"] = "Merhaba, CV asistanına şunu sordum: ",
            ["log"] = "Sohbet",
            ["full"] = "Asistan şu an için soru sınırına ulaştı. Sorunuzu doğrudan mesajla gönderebilirsiniz.",
            ["privacy"] = "Gizlilik",
        },
    };

    private static readonly SiteTexts En = new()
    {
        Language = "en", Path = "/en/", OwnName = "English", ChooseLanguage = "Choose language", Owner = "Suphi Bayrak, Bursa, Türkiye", Rights = "All rights reserved.",
        Title = "Suphi Bayrak | Senior Software Engineer, .NET",
        Projects = "Projects", Experience = "Experience", Skills = "Skills", Contact = "Contact",
        Menu = "Menu", Skip = "Skip to content", Greeting = "Hi, I’m Suphi Bayrak", OpenToWork = "Open to new roles",
        Write = "Send a message", ViewCv = "View CV", DownloadCv = "Download PDF", CvPages = "Suphi Bayrak résumé",
        All = "All", Details = "View details", Visit = "Open website", Close = "Close", WhatIDid = "What I did", Technologies = "Technologies",
        Education = "Education", Certificates = "Certifications", Languages = "Languages", Present = "present",
        NoProjects = "Projects will be here soon.",
        ContactTitle = "Let’s work together", ContactText = "Write to me about your project or open role. Your message reaches me directly.",
        Name = "Your name", Email = "Email", Subject = "Subject", Message = "Your message", Send = "Send",
        PrivacyPath = "/en/privacy", Privacy = "Privacy notice", BackToForm = "Back to the contact form", Home = "Home page",
        CaptchaNote = "When you start filling in the form, a Google reCAPTCHA box opens here.",
        CaptchaLabel = "Robot check",
        PrivacyNote = "I save your name, email and message so that I can reply to you. Details:",
        CopyEmail = "Copy email", Top = "Back to top",
        SceneLabel = "A mountain path from idea to design, build and a launch at the summit", Steps = ["Idea", "Design", "Build", "Launch"],
        Categories = new Dictionary<ProjectCategory, string>
        {
            [ProjectCategory.Enterprise] = "Enterprise", [ProjectCategory.ECommerce] = "E-commerce",
            [ProjectCategory.Healthcare] = "Healthcare", [ProjectCategory.Personal] = "Personal",
        },
        Script = new Dictionary<string, string>
        {
            ["required"] = "This field is required.", ["badMail"] = "Enter a valid email, for example name@company.com.",
            ["short"] = "The message needs at least 20 characters.", ["send"] = "Send", ["sending"] = "Sending",
            ["fail"] = "The message was not sent. Your text is still here, please try again.",
            ["tooMany"] = "Too many messages in a short time. Please try again in a few minutes.",
            ["robot"] = "Please tick the “I’m not a robot” box.",
            ["noCaptcha"] = "The robot check could not be opened. Check your connection and try again, or write to me by email.",
            ["sentTitle"] = "Your message has arrived", ["sentText"] = "I will reply as soon as I can.", ["again"] = "Write another message",
            ["copied"] = "Email copied", ["noCopy"] = "Could not copy, please select the address.",
            ["stop"] = "Pause motion", ["play"] = "Play motion",
        },
        Assistant = new Dictionary<string, string>
        {
            ["open"] = "Ask AI about my career",
            ["close"] = "Close chat",
            ["restart"] = "Restart chat",
            ["about"] = "Answers based on the CV",
            ["hello"] = "Hello! I’m the **AI Career Assistant**. I can answer your questions about Suphi Bayrak’s professional experience, technical skills, projects and career history.\n\nFeel free to ask me anything.",
            ["more"] = "More questions",
            ["next"] = "You can also ask",
            ["think"] = "Preparing an answer",
            ["field"] = "Your question",
            ["hint"] = "Type your question",
            ["send"] = "Send",
            ["small"] = "Answers come from AI. Don’t share personal details.",
            ["cleared"] = "Chat cleared.",
            ["undo"] = "Undo",
            ["retry"] = "Try again",
            ["long"] = "A question can have at most {0} characters.",
            ["network"] = "No answer came back. Please try again in a moment.",
            ["limit"] = "Too many questions in a short time. Please try again in a few minutes.",
            ["deneyim"] = "See in Experience",
            ["projeler"] = "See in Projects",
            ["yetkinlikler"] = "See in Skills",
            ["iletisim"] = "Write to Suphi Bayrak",
            ["write"] = "Send a message",
            ["subject"] = "My question from the CV assistant",
            ["draft"] = "Hello, I asked the CV assistant this: ",
            ["log"] = "Chat",
            ["full"] = "The assistant has reached its question limit for now. You can send your question as a message instead.",
            ["privacy"] = "Privacy",
        },
    };

    private static readonly SiteTexts Ar = new()
    {
        Language = "ar", Path = "/ar/", OwnName = "العربية", Direction = "rtl", Comma = "، ", ChooseLanguage = "اختيار اللغة", Owner = "Suphi Bayrak، بورصة، تركيا", Rights = "جميع الحقوق محفوظة.",
        Title = "Suphi Bayrak | Senior Software Engineer, .NET",
        Projects = "المشاريع", Experience = "الخبرة", Skills = "المهارات", Contact = "التواصل",
        Menu = "القائمة", Skip = "الانتقال إلى المحتوى", Greeting = "مرحبًا، أنا Suphi Bayrak", OpenToWork = "أرحّب بفرص عمل جديدة",
        Write = "إرسال رسالة", ViewCv = "عرض السيرة الذاتية", DownloadCv = "تنزيل PDF", CvPages = "السيرة الذاتية لـ Suphi Bayrak",
        All = "الكل", Details = "عرض التفاصيل", Visit = "فتح الموقع", Close = "إغلاق", WhatIDid = "ما أنجزته", Technologies = "التقنيات",
        Education = "التعليم", Certificates = "الشهادات", Languages = "اللغات", Present = "حتى الآن",
        NoProjects = "ستظهر المشاريع هنا قريبًا.",
        ContactTitle = "لنعمل معًا", ContactText = "اكتب لي عن مشروعك أو عن الوظيفة الشاغرة لديك. تصلني رسالتك مباشرة.",
        Name = "الاسم", Email = "البريد الإلكتروني", Subject = "الموضوع", Message = "الرسالة", Send = "إرسال",
        PrivacyPath = "/ar/privacy", Privacy = "حماية البيانات الشخصية", BackToForm = "العودة إلى نموذج التواصل", Home = "الصفحة الرئيسية",
        CaptchaNote = "عند البدء بملء النموذج يظهر هنا مربع Google reCAPTCHA.",
        CaptchaLabel = "التحقق من أنك لست روبوتًا",
        PrivacyNote = "أحفظ اسمك وبريدك الإلكتروني ورسالتك كي أتمكن من الرد عليك. التفاصيل:",
        CopyEmail = "نسخ البريد الإلكتروني", Top = "العودة إلى الأعلى",
        SceneLabel = "طريق جبلي من الفكرة إلى التصميم فالتطوير ثم الإطلاق عند القمة", Steps = ["الفكرة", "التصميم", "التطوير", "الإطلاق"],
        Categories = new Dictionary<ProjectCategory, string>
        {
            [ProjectCategory.Enterprise] = "مؤسسات", [ProjectCategory.ECommerce] = "تجارة إلكترونية",
            [ProjectCategory.Healthcare] = "الصحة", [ProjectCategory.Personal] = "شخصي",
        },
        Script = new Dictionary<string, string>
        {
            ["required"] = "هذا الحقل مطلوب.", ["badMail"] = "اكتب بريدًا إلكترونيًا صحيحًا، مثل \u2066name@company.com\u2069.",
            ["short"] = "يجب ألا تقل الرسالة عن 20 حرفًا.", ["send"] = "إرسال", ["sending"] = "جارٍ الإرسال",
            ["fail"] = "لم تُرسل الرسالة. ما كتبته ما زال موجودًا، حاول مرة أخرى.",
            ["tooMany"] = "أُرسلت رسائل كثيرة خلال وقت قصير. حاول مرة أخرى بعد بضع دقائق.",
            ["robot"] = "ضع علامة في مربع «أنا لست برنامج روبوت».",
            ["noCaptcha"] = "تعذّر فتح مربع التحقق. تأكد من اتصالك وحاول مرة أخرى، أو راسلني عبر البريد الإلكتروني.",
            ["sentTitle"] = "وصلت رسالتك", ["sentText"] = "سأرد عليك في أقرب وقت ممكن.", ["again"] = "كتابة رسالة جديدة",
            ["copied"] = "تم نسخ البريد الإلكتروني", ["noCopy"] = "تعذّر النسخ، حدّد العنوان يدويًا.",
            ["stop"] = "إيقاف الحركة", ["play"] = "تشغيل الحركة",
        },
        Assistant = new Dictionary<string, string>
        {
            ["open"] = "اسأل الذكاء الاصطناعي عن مسيرتي",
            ["close"] = "إغلاق المحادثة",
            ["restart"] = "بدء المحادثة من جديد",
            ["about"] = "إجابات من السيرة الذاتية",
            ["hello"] = "مرحبًا! أنا **AI Career Assistant**. يمكنني الإجابة عن أسئلتك حول الخبرة المهنية لـ Suphi Bayrak ومهاراته التقنية ومشاريعه ومسيرته المهنية.\n\nاسألني ما تشاء.",
            ["more"] = "أسئلة أخرى",
            ["next"] = "يمكنك أن تسأل أيضًا",
            ["think"] = "جارٍ إعداد الإجابة",
            ["field"] = "سؤالك",
            ["hint"] = "اكتب سؤالك",
            ["send"] = "إرسال",
            ["small"] = "الإجابات من الذكاء الاصطناعي. لا تكتب معلومات شخصية.",
            ["cleared"] = "تم مسح المحادثة.",
            ["undo"] = "تراجع",
            ["retry"] = "إعادة المحاولة",
            ["long"] = "يجب ألا يزيد السؤال على {0} حرف.",
            ["network"] = "تعذّر الحصول على إجابة. حاول مرة أخرى بعد قليل.",
            ["limit"] = "طُرحت أسئلة كثيرة خلال وقت قصير. حاول مرة أخرى بعد بضع دقائق.",
            ["deneyim"] = "عرض في قسم الخبرة",
            ["projeler"] = "عرض في المشاريع",
            ["yetkinlikler"] = "عرض في المهارات",
            ["iletisim"] = "راسل Suphi Bayrak",
            ["write"] = "إرسال رسالة",
            ["subject"] = "سؤالي من مساعد السيرة الذاتية",
            ["draft"] = "مرحبًا، سألتُ مساعد السيرة الذاتية: ",
            ["log"] = "المحادثة",
            ["full"] = "بلغ المساعد الحد الأقصى للأسئلة حاليًا. يمكنك إرسال سؤالك في رسالة.",
            ["privacy"] = "الخصوصية",
        },
    };

    /// <summary>Dil seçicideki sıra. Alanlar yazıldıkları sırayla kurulduğu için en sonda durmalı.</summary>
    public static readonly IReadOnlyList<SiteTexts> Every = [Tr, En, Ar];
}
