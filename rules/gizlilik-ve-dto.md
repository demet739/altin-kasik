# Gizlilik ve DTO Kuralı
- Veritabanı Entity sınıfları hiçbir zaman API'den doğrudan döndürülmez; DTO kullanılması zorunludur.
- Connection string, şifre ve API anahtarları kaynak koda gömülmez; `.gitignore` ile korunur ve `appsettings.example.json` şablonu eklenir.