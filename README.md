<div align="center">
  <img src="Assets/app.ico" alt="CicdLight icon" width="64" height="64" />

  # CicdLight

  **Lekki monitor Azure DevOps i GitHub Actions w zasobniku systemowym Windows.**  
  **A lightweight Azure DevOps and GitHub Actions monitor for the Windows system tray.**

  .NET 10 · WinUI 3 · Windows App SDK · H.NotifyIcon

  [🇵🇱 Polski](#-polski) · [🇬🇧 English](#-english) · [Pobierz / Download](https://github.com/mateusznj/CicdLight/releases/latest) · [Strona projektu / Project site](https://cicdlight.github.io/)

  <a href="https://github.com/mateusznj/CicdLight/actions/workflows/build.yml"><img src="https://img.shields.io/github/actions/workflow/status/mateusznj/CicdLight/build.yml?branch=main&label=build" alt="Build status" /></a>
  <a href="https://github.com/mateusznj/CicdLight/releases"><img src="https://img.shields.io/github/downloads/mateusznj/CicdLight/total?label=downloads" alt="Total downloads across all releases" /></a>
  <a href="https://github.com/mateusznj/CicdLight/releases/latest"><img src="https://img.shields.io/github/v/release/mateusznj/CicdLight?label=version" alt="Latest release version" /></a>
</div>

<table align="center">
  <tr>
    <td align="center"><img src="Assets/demo-popup-builds-releases.png" alt="Demo popup with recent pipelines, releases, last deployment time, and environment progress bars" width="320" /><br /><sub>Buildy i wydania z czasem ostatniego deployu i paskami środowisk / Builds and releases with last deployment time and environment bars</sub></td>
    <td align="center"><img src="Assets/demo-popup-pull-requests.png" alt="Demo popup with releases, pull requests, and unresolved comment counts" width="320" /><br /><sub>Pull requesty i nierozwiązane komentarze / Pull requests and unresolved comments</sub></td>
  </tr>
</table>

<p align="center"><strong>Powiadomienia systemowe / System notifications</strong></p>
<table align="center">
  <tr>
    <td align="center"><img src="Assets/demo-notification-build-failed.png" alt="CicdLight notification for a failed build" width="320" /><br /><sub>Nieudany build / Build failed</sub></td>
    <td align="center"><img src="Assets/demo-notification-build-fixed.png" alt="CicdLight notification for a recovered build" width="320" /><br /><sub>Naprawiony build / Build recovered</sub></td>
  </tr>
  <tr>
    <td align="center"><img src="Assets/demo-notification-pr-comment.png" alt="CicdLight notification for a new unresolved pull request comment" width="320" /><br /><sub>Nierozwiązany komentarz w PR / Unresolved PR comment</sub></td>
    <td align="center"><img src="Assets/demo-notification-test.png" alt="CicdLight test notification" width="320" /><br /><sub>Test powiadomień / Notification test</sub></td>
  </tr>
  <tr>
    <td align="center" colspan="2"><img src="Assets/demo-notification-update.png" alt="CicdLight notification that an update is available" width="320" /><br /><sub>Dostępna aktualizacja / Update available</sub></td>
  </tr>
</table>
<p align="center"><sub>Wszystkie zrzuty zawierają dane demonstracyjne. / All screenshots use demo data.</sub></p>

---

## 🇵🇱 Polski

CicdLight to niewielka aplikacja, która pozwala śledzić buildy i pull requesty w Azure DevOps oraz uruchomienia workflowów GitHub Actions bez ciągłego otwierania przeglądarki.

### Funkcje

**Ikona w zasobniku systemowym (tray):**

| Ikona | Stan | Opis |
|---|---|---|
| ![Zielona ikona statusu](Assets/tray-status-ok.svg) | **Zielony - OK** | Brak aktywnego builda i problemów z PR-ami. |
| ![Niebieska ikona statusu](Assets/tray-status-running.svg) | **Niebieski - build w toku** | Trwa build lub wydanie. |
| ![Żółta ikona statusu](Assets/tray-status-warning.svg) | **Żółty - review, komentarze lub ostrzeżenie** | PR oczekuje na Twoje review albo ma nierozwiązane komentarze, albo build lub wydanie zakończyło się z ostrzeżeniem. |
| ![Czerwona ikona statusu](Assets/tray-status-failed.svg) | **Czerwony - niepowodzenie** | Build lub wydanie zakończyło się niepowodzeniem. |
| ![Szara ikona statusu](Assets/tray-status-unknown.svg) | **Szary - brak danych** | Brak konfiguracji lub błąd pobierania statusu. |

- **Szybki podgląd:** ostatnie buildy (pipeline + branch), wydania z czasem ostatniego wdrożenia i segmentowanym paskiem stanu środowisk, PR-y Azure DevOps i GitHub oczekujące na review oraz Twoje PR-y. Przy PR-ach wyświetlana jest liczba nierozwiązanych wątków komentarzy. Kliknięcie elementu otwiera go w przeglądarce; przycisk odświeżania pozwala natychmiast pobrać aktualne dane.
- **Połączenia:** lista repozytoriów GitHub i projektów Azure DevOps, każde z osobnym kluczem i wyborem obserwowanych pipeline'ów. Połączenie można tymczasowo wyłączyć bez usuwania jego konfiguracji. Menu pozwala otworzyć osobno każdy skonfigurowany projekt Azure DevOps lub repozytorium GitHub. Sekret jest szyfrowany DPAPI (`CurrentUser`).
- **GitHub Actions:** statusy ostatnich uruchomień wyświetlane obok buildów Azure DevOps. Publiczne repozytoria nie wymagają tokenu; prywatne używają tokenu przypisanego do danego repozytorium. Po osiągnięciu limitu API CicdLight wstrzymuje zapytania do czasu resetu i automatycznie ponawia odświeżanie.
- **GitHub pull requests:** otwarte PR-y przypisane do zalogowanego użytkownika jako autora lub osoby proszonej o review. Wymagany jest token GitHub, aby rozpoznać bieżącego użytkownika; do repozytoriów prywatnych token jest wymagany również do odczytu PR-ów.
- **Aktualizacje:** po wykryciu nowego wydania aplikacja pyta, czy pobrać i zainstalować właściwy instalator MSI (x64 lub ARM64); możesz też sprawdzić aktualizacje ręcznie w ustawieniach.
- **PR-y per projekt i repozytorium:** w ustawieniach połączenia Azure DevOps możesz włączyć PR-y dla wybranych projektów, a w obrębie projektu wybrać repozytoria, z których mają być pokazywane (domyślnie wszystkie).
- **Powiadomienia systemowe:** globalny wyłącznik oraz ustawienia per projekt dla nieudanych i naprawionych buildów, nowych próśb o review oraz nierozwiązanych komentarzy w PR-ach. Każdy rodzaj powiadomienia ma własną ikonę (build, pull request, komentarze). Testowy przycisk w **Ustawienia → Ogólne** wysyła kolejno przykłady wszystkich powiadomień.
- **Alerty o komentarzach w PR-ach:** w **Ustawienia → Ogólne** osobno włączasz alert (żółta ikona i toasty) dla nierozwiązanych komentarzy w Twoich PR-ach (domyślnie włączone) i w pozostałych PR-ach (domyślnie wyłączone). Tooltip ikony pokazuje osobne liczniki „moje” i „inne”.
- **ETA buildów:** dla trwających buildów popup pokazuje szacowany czas do końca (mediana ostatnich udanych uruchomień tego samego pipeline'u, preferowany ten sam branch; minimum 3 próbki), a tooltip wiersza szczegóły. Funkcję można wyłączyć w **Ustawienia → Ogólne**.
- **Ochrona tokenu PAT:** szyfrowanie DPAPI (`CurrentUser`); ustawienia zapisane w `%APPDATA%\CicdLight\settings.json`.
- **Integracja z Windows:** opcjonalny autostart oraz uruchamianie tylko jednej instancji.

### Pobieranie i instalacja

Nowości w wersji 1.4.2 opisano w [informacjach o wydaniu](RELEASE_NOTES/RELEASE_NOTES_v1.4.2.md).

1. Przejdź do [najnowszego wydania (GitHub Releases)](https://github.com/mateusznj/CicdLight/releases/latest).
2. Pobierz odpowiedni instalator z sekcji **Assets** i uruchom go.
3. Uruchom CicdLight i otwórz **Settings**. Wybierz dostawcę, podaj organizację i projekt Azure DevOps wraz z PAT albo repozytorium GitHub wraz z opcjonalnym tokenem. Każde połączenie dodaj osobno, a potem w jego wierszu kliknij **Skonfiguruj monitorowanie** i wybierz obserwowane pipeline'y, powiadomienia oraz repozytoria PR-ów.

Do odczytu uruchomień Actions w prywatnych repozytoriach użyj fine-grained tokena z uprawnieniem **Actions: Read**. Do odczytu PR-ów token musi mieć uprawnienie **Pull requests: Read**; token jest też potrzebny do rozpoznania Twoich PR-ów i próśb o review. Dostęp do publicznych uruchomień Actions nie wymaga tokenu.

### Wymagania

- Windows 10 w wersji 1809 (build 17763) lub nowszy.
- Co najmniej jedno połączenie Azure DevOps (PAT dla danego projektu) lub repozytorium GitHub; prywatne repozytoria wymagają własnego tokenu GitHub.
- .NET 10 SDK **tylko do budowania aplikacji ze źródeł**.

### Uruchomienie ze źródeł

```powershell
dotnet run
```

Aby uruchomić aplikację z fikcyjnymi danymi (np. do zrzutów ekranu, bez konfiguracji połączeń), ustaw `CICDLIGHT_DEMO=1`; w tym trybie popup otwiera się automatycznie po kilku sekundach. Jeśli ustawiasz zmienną w systemowych zmiennych użytkownika, uruchom ponownie VS Code, aby nowe procesy ją odziedziczyły. Możesz też ustawić ją tylko dla bieżącej sesji PowerShell i uruchomić aplikację:

```powershell
$env:CICDLIGHT_DEMO = '1'
dotnet run
```

Publikacja samodzielnej wersji (unpackaged, self-contained):

```powershell
dotnet publish -c Release -r win-x64 --self-contained -o publish
```

### Wymagane uprawnienia PAT

- `Build (Read)`
- `Code (Read)`
- `Release (Read)`
- `Project and Team (Read)` - potrzebne, gdy lista projektów w ustawieniach jest pusta.

Fine-grained token GitHub dla prywatnego repozytorium wymaga **Actions: Read** i **Pull requests: Read**.

### Planowane możliwości

Pełniejszy plan funkcji, integracji GitHub i Azure DevOps oraz Team Status znajduje się w [ROADMAP.md](ROADMAP.md).

---

## 🇬🇧 English

CicdLight is a lightweight Windows system tray app for monitoring Azure DevOps builds and pull requests alongside GitHub Actions workflow runs.

### Features

**System tray status:**

| Icon | Status | Description |
|---|---|---|
| ![Green status icon](Assets/tray-status-ok.svg) | **Green - OK** | No active builds or PR issues. |
| ![Blue status icon](Assets/tray-status-running.svg) | **Blue - build in progress** | A build or release is running. |
| ![Yellow status icon](Assets/tray-status-warning.svg) | **Yellow - review, comments or warning** | A PR is awaiting your review or has unresolved comments, or a build or release finished with a warning. |
| ![Red status icon](Assets/tray-status-failed.svg) | **Red - failed** | A build or release has failed. |
| ![Gray status icon](Assets/tray-status-unknown.svg) | **Gray - no status** | No configuration or a status retrieval error. |

- **At-a-glance overview:** recent builds (pipeline + branch), releases with the last deployment time and a segmented environment status bar, Azure DevOps and GitHub PRs awaiting review and your own PRs. Each PR shows its unresolved comment thread count. Click an item to open it in the browser; use the refresh button to fetch the latest data immediately.
- **Connections:** a list of GitHub repositories and Azure DevOps projects, each with its own credential and selected pipelines. Connections can be temporarily disabled without removing their configuration. The menu can open each configured Azure DevOps project or GitHub repository separately. Secrets are protected with Windows DPAPI (`CurrentUser`).
- **GitHub Actions:** recent workflow runs shown alongside Azure DevOps builds. Public repositories need no token; private repositories use a token stored on that repository's connection. When the API rate limit is reached, CicdLight pauses requests until reset and automatically resumes refreshing.
- **GitHub pull requests:** open PRs authored by the authenticated user or requesting their review. A GitHub token is required to identify the current user; private repositories also require a token to read PRs.
- **Updates:** when a new release is detected, the app asks whether to download and install the appropriate MSI (x64 or ARM64); you can also check for updates manually in Settings.
- **PRs per project and repository:** in an Azure DevOps connection's settings you can enable PRs for selected projects and, within a project, choose which repositories to show (all by default).
- **System notifications:** a global switch and per-project options for failed and recovered builds, new review requests, and unresolved PR comments. Each kind of notification has its own icon (build, pull request, comments). The test button in **Settings → General** sends an example of every notification in turn.
- **PR comment alerts:** in **Settings → General** you choose separately whether unresolved comments turn the tray icon yellow and raise toasts for your own PRs (on by default) and for other PRs (off by default). The tray tooltip lists "mine" and "other" counts separately.
- **Build ETA:** running builds show the estimated time left in the popup (median of recent successful runs of the same pipeline, preferring the same branch; at least 3 samples), with details in the row tooltip. It can be turned off in **Settings → General**.
- **PAT protection:** Windows DPAPI encryption (`CurrentUser`); settings stored in `%APPDATA%\CicdLight\settings.json`.
- **Windows integration:** optional startup with Windows and single-instance execution.

### Download and installation

See the [v1.4.2 release notes](RELEASE_NOTES/RELEASE_NOTES_v1.4.2.md) for what's new.

1. Open the [latest GitHub Release](https://github.com/mateusznj/CicdLight/releases/latest).
2. Download the appropriate installer from **Assets** and run it.
3. Open **Settings** and choose a provider. Add each Azure DevOps organization/project with its PAT or each GitHub repository with its optional token as a separate connection. Then click **Configure monitoring** in that connection's row to choose the pipelines, notifications, and PR repositories to monitor.

For private repositories, use a fine-grained token with **Actions: Read** and **Pull requests: Read** access. A token is also required to identify your own PRs and review requests. Public Actions runs can be read without a token.

### Requirements

- Windows 10 version 1809 (build 17763) or later.
- At least one Azure DevOps project connection (with its PAT) or GitHub repository; private GitHub repositories require a token on that repository's connection.
- .NET 10 SDK **only if building from source**.

### Run from source

```powershell
dotnet run
```

To run the app with fake data (e.g. for screenshots, without configuring connections), set `CICDLIGHT_DEMO=1`; in this mode the popup opens automatically after a few seconds. If you set the variable in Windows user environment variables, restart VS Code so new processes inherit it. Alternatively, set it for the current PowerShell session and run the app:

```powershell
$env:CICDLIGHT_DEMO = '1'
dotnet run
```

Publish a self-contained unpackaged build:

```powershell
dotnet publish -c Release -r win-x64 --self-contained -o publish
```

### Required PAT permissions

- `Build (Read)`
- `Code (Read)`
- `Release (Read)`
- `Project and Team (Read)` - required when the project list in settings is empty.

`Work Items` is not required.

Fine-grained GitHub tokens for private repositories require **Actions: Read** and **Pull requests: Read**.

### Roadmap ideas

See [ROADMAP.md](ROADMAP.md) for the feature plan, GitHub and Azure DevOps integration outline, and Team Status.
