# 🎵 PONUTCE — Quiz Muzyczny

![Unity](https://img.shields.io/badge/Engine-Unity%20(C%23)-black?style=for-the-badge&logo=unity)
![Platform](https://img.shields.io/badge/Platform-PC%20Desktop-4f46e5?style=for-the-badge&logo=windows)
![API](https://img.shields.io/badge/API-Deezer%20REST-ff0092?style=for-the-badge&logo=deezer)
![Git](https://img.shields.io/badge/Workflow-Git%20%26%20GitHub-f05032?style=for-the-badge&logo=git)

**PONUTCE** (*Po Nutce*) to desktopowy quiz muzyczny stworzony w silniku **Unity**, w którym zadaniem gracza jest jak najszybsze odgadnięcie tytułu lub wykonawcy utworu na podstawie krótkiego fragmentu dźwiękowego. Z każdą kolejną próbą odblokowywany jest dłuższy wycinek nagrania, a okładka albumu stopniowo nabiera ostrości.

> 🔗 **Strona projektu:** https://projektponutce.github.io/projektponutce/  
> 💬 **Społeczność Discord:** https://discord.com/invite/R3EWEQKbjx

---

## 📖 O projekcie i geneza pomysłu

### Od gry Roguelike do Quizu Muzycznego
Pierwotnym założeniem naszego zespołu było stworzenie gry z gatunku **Roguelike** z proceduralnie generowanymi poziomami, systemem walki oraz rozwojem postaci. Po szczegółowej analizie harmonogramu projektu zawodowego oraz dostępnych zasobów podjęliśmy świadomą decyzję o zmianie koncepcji:

- **Ograniczenia zasobów graficznych:** brak dedykowanych zestawów sprite'ów, animacji postaci oraz czasu na ich ręczne przygotowanie.
- **Zarządzanie czasem (Scope Management):** dopracowanie mechanik roguelike wymagałoby znacznie dłuższego cyklu produkcyjnego niż ramy czasowe projektu.
- **Skupienie na jakości:** wybór quizu muzycznego pozwolił nam skoncentrować się na dopracowanej logice aplikacji, przetwarzaniu audio w czasie rzeczywistym, integracji z zewnętrznym API oraz spójnym, nowoczesnym interfejsie użytkownika.

---

## ✨ Główne funkcjonalności

### 🎧 Rozgrywka i system 5 prób
Gracz ma maksymalnie **5 szans** na odgadnięcie wylosowanego utworu. Każde pominięcie lub błędny strzał wydłuża odtwarzany fragment oraz zmniejsza stopień rozpikselowania okładki albumu:

| Próba | Czas nagrania | Bazowa punktacja | Rozdzielczość okładki |
| :---: | :---: | :---: | :---: |
| **1** | `0.1 s` | **1000 pkt** | `8 × 8 px` |
| **2** | `1.0 s` | **800 pkt** | `12 × 12 px` |
| **3** | `3.0 s` | **600 pkt** | `18 × 18 px` |
| **4** | `5.0 s` | **400 pkt** | `26 × 26 px` |
| **5** | `10.0 s` | **200 pkt** | `38 × 38 px` |

- **Inteligentna weryfikacja odpowiedzi:** system ignoruje wielkość liter, znaki diakrytyczne oraz dopiski w nawiasach (np. *feat.*, *Remix*), a dzięki algorytmowi **odległości Levenshteina** wybacza drobne literówki.
- **Trafienie częściowe (Wykonawca):** podanie samego artysty nagradzane jest bonusem **+150 pkt**, odsłonięciem wykonawcy pod okładką oraz zawężeniem podpowiedzi wyłącznie do jego utworów.
- **Autouzupełnianie na żywo:** dynamiczna lista podpowiedzi filtrowana na podstawie utworów z aktualnie wybranej playlisty.

### 🔄 Tryb Od Tyłu (Reverse Mode — mnożnik ×1.5)
- Odtwarzanie próbek dźwiękowych **od tyłu** poprzez proceduralne odwrócenie bufora danych PCM z zachowaniem kanałów stereo.
- Wszystkie zdobyte punkty (w tym premie za serię i trafienie wykonawcy) są mnożone przez **×1.5**.
- Wbudowane zabezpieczenie blokuje aktywację trybu wstecznego w rundzie, w której gracz odsłuchał już utwór w trybie normalnym.

### 👾 Tryb 8-Bit (8-Bit Mode — mnożnik ×1.3)
- Przetwarzanie próbek dźwiękowych w stylu **retro chiptune** poprzez proceduralną modyfikację bufora danych PCM (efekt *bitcrusher* i *downsampler* z zachowaniem kanałów stereo).
- Wszystkie zdobyte punkty (w tym premie za serię i trafienie wykonawcy) są mnożone przez **×1.3**, a w połączeniu z Trybem Od Tyłu łączny mnożnik wzrasta do **×1.95**.
- Wbudowane zabezpieczenie blokuje aktywację filtra 8-bitowego w rundzie, w której gracz odsłuchał już utwór w czystej, nieprzetworzonej wersji.

### 🌐 Integracja z Deezer API i selektor playlist
- Pobieranie list odtwarzania użytkownika, metadanych utworów, okładek albumów oraz 30-sekundowych podglądów audio bezpośrednio z **Deezer API**.
- Rozwijane menu w lewym górnym rogu z okładkami playlist, nazwą twórcy, liczbą utworów, zapisywaniem ostatniego wyboru (`PlayerPrefs`) oraz automatycznym odfiltrowywaniem list systemowych.

### 🎨 Oprawa wizualna „Midnight Glass” i motywy specjalne
- **Proceduralne UI:** zaokrąglone karty i pigułki generowane wektorowo (SDF), ciemne tło gradientowe oraz dynamiczna poświata dopasowująca barwę do dominującego koloru aktualnej okładki.
- **Wizualizer widma dźwięku (FFT):** animowane słupki reagujące na częstotliwości odtwarzanego utworu w czasie rzeczywistym.
- **Szafa grająca (Historia utworów):** panel boczny prezentujący ostatnio rozgrywane piosenki wraz z czasem odgadnięcia, punktacją i bezpośrednim przekierowaniem do utworu w serwisie Deezer.
- **Motyw Świąteczny:** po wybraniu playlisty świątecznej aktywuje się dedykowana oprawa z dwuwarstwowym padającym śniegiem, migoczącą girlandą lampek choinkowych oraz przelatującą spadającą gwiazdą.
- **Animacja ładowania utworu:** proceduralny pierścień ładowania na przycisku odtwarzania oraz szklana pigułka statusu z miniaturowym spinnerem, animowanymi kropkami i świetlistym paskiem postępu podczas pobierania i ładowania nagrania.
- **Statystyki i osiągnięcia:** przycisk „Statystyki” w prawym górnym rogu otwierający okno podsumowania zapisywane w `PlayerPrefs` (liczba rozegranych utworów, skuteczność %, rekord serii, najszybszy strzał, ulubiona playlista, suma punktów, rozkład trafień według czasu, odznaki osiągnięć oraz resetowanie danych).
- **Regulacja głośności i wyciszenie:** suwak głośności (`0%–100%`) z procentowym podglądem oraz przyciskiem wyciszenia (`Mute`) w lewym dolnym rogu z zapisem ustawień.

---

## 🌍 Ekosystem projektu (Strona WWW & Discord)

Projekt został rozbudowany o zaplecze webowe i społecznościowe ułatwiające dystrybucję gry oraz rozwijanie bazy utworów:

- **Strona internetowa projektu:**
  - Interaktywna makieta prezentująca działanie aplikacji, opis mechanik oraz galeria zrzutów ekranu.
  - Sekcja pobierania aktualnej wersji gry na PC.
  - **Formularz propozycji utworów** zintegrowany przez **Discord Webhook** — zgłoszenia graczy trafiają bezpośrednio na kanał moderacji, skąd administratorzy dodają nowe utwory do playlist na Deezerze.
- **Serwer Discord:**
  - Społecznościowe centrum projektu z kanałami informacyjnymi, ogłoszeniami aktualizacji oraz sekcją propozycji i zgłaszania błędów.

---

## 🛠️ Technologie i organizacja pracy

| Obszar | Wykorzystane rozwiązania |
| :--- | :--- |
| **Silnik i język** | Unity, C#, TextMeshPro (TMP), UnityWebRequest |
| **Audio i grafika** | Proceduralne tekstury `Texture2D` (SDF), analiza widma `GetSpectrumData` (FFT), manipulacja buforem `AudioClip` PCM |
| **Zewnętrzne usługi** | Deezer REST API, Discord Webhooks |
| **Kontrola wersji** | Git & GitHub (wspólne repozytorium zespołowe, dedykowany `.gitignore` pod Unity, praca na osobnych gałęziach *feature branches*) |

---

## 🚀 Uruchomienie projektu lokalnie

1. **Sklonuj repozytorium:**
   ```bash
   git clone [https://github.com/projektponutce/projektponutce.git](https://github.com/projektponutce/projektponutce.git)
   ```
2. **Otwórz projekt w Unity Hub:**
   * Wybierz folder z projektem i uruchom go w odpowiedniej wersji edytora Unity.
3. **Skonfiguruj źródło playlist:**
   * Otwórz główną scenę gry i zaznacz obiekt zawierający komponent `MusicPlayer`.
   * W polu **`User Id`** wpisz identyfikator konta Deezer przechowującego publiczne playlisty quizu.
4. **Uruchom grę:**
   * Naciśnij przycisk **Play** w edytorze Unity lub zbuduj aplikację desktopową przez `File → Build Settings → PC, Mac & Linux Standalone`.

**Lub po prostu odwiedź naszą stronę internetową, aby pobrać już gotową wyeksportowaną grę! (obecnie tylko na Windows)**
---
