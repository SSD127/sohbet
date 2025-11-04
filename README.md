# SocketChat

Basit bir .NET Framework 4.8 soket sohbet uygulaması: konsol tabanlı bir sunucu (`ChatServer`) ve WinForms istemci (`ChatClient`).

## Gereksinimler
- Visual Studio 2022 (veya MSBuild) + .NET Framework 4.8 geliştirme bileşenleri
- Windows 10+ (test edildi)

## Derleme
### Visual Studio ile
1. `SocketChat.sln` dosyasını açın.
2. Çözümü `Debug` veya `Release` modunda Derle (Build) edin.
3. Çıktılar: `ChatServer/bin/<Config>/ChatServer.exe` ve `ChatClient/bin/<Config>/ChatClient.exe`.

### Komut satırı (MSBuild) ile
```bat
msbuild SocketChat.sln /p:Configuration=Release
```

## Çalıştırma
### Sunucu
- Visual Studio: `ChatServer` projesini Başlat.
- EXE: `ChatServer.exe [port]` (varsayılan: 5000)

### İstemci
1. `ChatClient.exe` çalıştırın.
2. `Host`, `Port` ve `Nick` alanlarını doldurun.
3. `Connect` ile bağlanın, mesajı yazıp `Send` ile gönderin, `Disconnect` ile ayrılın.

## Protokol (özet)
- İlk mesaj: `NICK <kullaniciAdi>`
- Mesaj gönder: `MSG <metin>`
- Ayrıl: `QUIT`
- Sunucu yayınları: katılma/ayrılma bildirimleri ve diğer istemcilerin mesajları satır bazlı gelir.

## Notlar ve İyileştirme Önerileri
- Hata durumları kullanıcıya bildiriliyor; yeniden bağlanma/otomatik tekrar deneme eklenebilir.
- Sunucu çok temel yayın mantığına sahip; oda/kanal, kullanıcı listesi, mesaj geçmişi gibi özellikler eklenebilir.
- Ağ hataları için zaman aşımı ve keep-alive geliştirilebilir.

## Lisans
Varsayılan olarak telif hakkı saklıdır. Açık kaynak lisansı istiyorsanız (ör. MIT), repo köküne `LICENSE` ekleyin.


