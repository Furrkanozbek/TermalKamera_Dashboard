# Termal Kamera Projesi (Thermal Camera Project)

Bu proje, termal kamera verilerini işleyen, kaydeden ve anlık olarak istemcilere (client) sunan bir .NET 8 uygulamasıdır. İçerisinde verileri sunan bir **API** ve arka planda işlemleri yürüten bir **Worker (Servis)** projesi bulunmaktadır.

## 💻 Sistem Gereksinimleri (Sıfır Bilgisayarda Kurulum)

Bu projeyi daha önce hiçbir geliştirme ortamı kurulmamış (sıfır) bir bilgisayarda çalıştırmak için aşağıdaki kurulumları yapmanız gerekmektedir:

### 1. .NET 8.0 SDK Kurulumu
Uygulamanın derlenip çalışabilmesi için Microsoft'un .NET altyapısına ihtiyacınız vardır.
1. [İndirme sayfasına gidin (Download .NET 8.0 SDK)](https://dotnet.microsoft.com/en-us/download/dotnet/8.0).
2. **SDK (Software Development Kit)** başlığı altından işletim sisteminize uygun olan sürümü (genellikle Windows x64) indirin.
3. İndirdiğiniz kurulum dosyasını çalıştırın ve standart adımları takip ederek (Install) kurulumu tamamlayın.
4. Kurulumun başarılı olup olmadığını test etmek için **Komut İstemi'ni (CMD)** açıp şu komutu yazabilirsiniz:
   ```bash
   dotnet --version
   ```
   Ekranda `8.0.xxx` gibi bir sürüm numarası görüyorsanız kurulum başarılıdır.

### 2. (Opsiyonel) Kod Editörü Kurulumu
Eğer kodları incelemek isterseniz aşağıdaki ücretsiz araçlardan birini kurabilirsiniz:
- **Visual Studio 2022 Community** (Önerilen)
- **Visual Studio Code** 

---

## 🚀 Projeyi Çalıştırma Adımları

Projeyi bilgisayarınıza attığınız klasörde çalıştırmak için aşağıdaki adımları izleyin:

### 1. Veritabanı ve Paketlerin Ayarlanması
Proje veritabanı olarak **SQLite** kullanmaktadır. Ekstra bir SQL veritabanı sunucusu kurmanıza gerek yoktur. Gerekli veritabanı dosyası ve tüm NuGet bağımlılıkları (kütüphaneler), projeyi ilk çalıştırdığınız anda otomatik olarak indirilecek ve oluşturulacaktır.

### 2. API Projesini Çalıştırma
API projesi, uygulamaya ait uç noktaları ve SignalR (anlık veri akışı) bağlantılarını barındırır.

1. Projenin ana dizininde (yani `TermalKamera.sln` dosyasının bulunduğu klasörde) **Komut İstemi (CMD)** veya **PowerShell** açın. Klasör yolundayken adres çubuğuna `cmd` yazıp Enter'a basarak kolayca açabilirsiniz.
2. API'yi başlatmak ve sadece `5000` portundan (localhost:5000) hizmet vermesini sağlamak için aşağıdaki komutu çalıştırın:
   ```bash
   dotnet run --project src/TermalKamera.API --urls "http://localhost:5000"
   ```
3. Uygulama derlenecek (build) ve çalışmaya başlayacaktır. Siyah ekranda şu yazıyı gördüğünüzde API başarıyla ayağa kalkmış demektir: 
   `Now listening on: http://localhost:5000`

### 3. Worker Projesini Çalıştırma
Arka planda termal kameralardan verileri okuyan veya sürekli olarak çalışan servis projesini başlatmak isterseniz, **yeni bir komut penceresi (CMD)** daha açarak aynı proje klasöründe şu komutu çalıştırabilirsiniz:
```bash
dotnet run --project src/TermalKamera.Worker
```

---

## 🛑 Uygulamayı Durdurma
Çalışan projeyi durdurmak ve kapatmak için, uygulamanın çalıştığı terminal penceresine tıklayın ve klavyeden **`Ctrl + C`** tuş kombinasyonuna basın.

---

> **ÖNEMLİ NOT:** Bu projedeki kodların yapısı olduğu gibi korunmuş olup hiçbir kod değişikliği yapılmamıştır. Yalnızca sistem ortamının hazırlanması ve uygulamanın en yalın haliyle ayağa kaldırılması hedeflenmiştir.
