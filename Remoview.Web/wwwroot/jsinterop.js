window.localStorageFunctions = {
    setItem: function (key, value) {
        localStorage.setItem(key, value);
    },
    getItem: function (key) {
        return localStorage.getItem(key);
    },
    removeItem: function (key) {
        localStorage.removeItem(key);
    },

    // --- YENİ FONKSİYONLAR ---

    // 1. Tema Değiştirme (Buton buna basacak)
    toggleTheme: function () {
        // "theme" anahtarının o anki değerini oku
        var currentTheme = localStorage.getItem('theme');

        // Değeri tersine çevir
        var newTheme = (currentTheme === 'light-mode') ? 'dark-mode' : 'light-mode';

        // Yeni temayı hafızaya kaydet
        localStorage.setItem('theme', newTheme);

        // Temayı <body> etiketine uygula
        document.body.className = newTheme;

        // Yeni tema adını C# tarafına geri döndür (ikonu değiştirmek için)
        return newTheme;
    },

    // 2. Temayı Yükle (Site açılırken bu çalışacak)
    applyInitialTheme: function () {
        var savedTheme = localStorage.getItem('theme');

        if (savedTheme) {
            // Kayıtlı tema varsa uygula
            document.body.className = savedTheme;
        } else {
            // Kayıtlı tema yoksa, varsayılan olarak koyu modu ayarla
            document.body.className = 'dark-mode';
            localStorage.setItem('theme', 'dark-mode');
        }
    }
};