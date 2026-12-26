# ViewerTick

Shows how many people are watching your YouTube live stream, right now, in three places:

- on the picture, in **OBS** and **vMix**;
- on a big panel that only you see;
- on an **Ulanzi TC001** pixel clock running [AWTRIX NG](https://github.com/Blueforcer/awtrix-ng) or [AWTRIX 3](https://github.com/Blueforcer/awtrix3).

No more "how many people are watching?" every five minutes =)

Free, for Windows, Mac and Android. In English and Portuguese. [Português, mais abaixo](#português).

<p><img src="docs/window.png" width="420" alt="ViewerTick window live: 139 people watching, in LED dots inside a red on-air frame, with the OBS and vMix options below"></p>

<p><img src="docs/overlay.png" width="420" alt="The number as it appears on the picture: a pixel eye, the word LIVE and 139 in LED dots, watching on YouTube"></p>

**This is a beta.** What has been checked so far:

| Part | State |
|---|---|
| OBS and vMix | Tested with both |
| Reading YouTube | Used with a real stream |
| Clock | Tested on a real Ulanzi TC001 with AWTRIX NG, from Windows. AWTRIX 3 only with a pretend clock |
| Mac app | Used on a real Mac |
| Android app | New. Tried automatically on Android 8 and 14, with a pretend stream and both kinds of clock, **not yet on a real phone** |

## Start

1. Download the file for your device from [Releases](https://github.com/jferreira482/ViewerTick/releases) and open it. [What each device asks](#install).
2. Paste your [YouTube key](#youtube-key).
3. Type the channel, for example `@mychannel`, or paste the stream link. The link also works for unlisted streams and for other people's channels.
4. Press **Start** and leave ViewerTick open.

The number changes every 30 seconds. With the Mac or phone asleep it stops. `--` means YouTube sent no number: nobody is watching yet, or the count is hidden. Private streams cannot be read.

### Install

| | File | The first time |
|---|---|---|
| Windows 10, 11 | `ViewerTick.exe` | Nothing to install. Windows may show a warning, because the file is not signed |
| Mac, macOS 11 or later | `ViewerTick-Mac.zip` | Open the zip and move ViewerTick to Applications. macOS blocks it, because it is not signed with a paid Apple account: open it once, then go to System Settings, Privacy & Security, and choose Open Anyway. After an update, the Mac may ask for your password so ViewerTick can read the saved key: choose Always Allow |
| Android 7 or later | `ViewerTick.apk` | Android asks you to allow installing from your browser or file manager |

| | Windows | Mac | Android |
|---|---|---|---|
| Number on the clock | Yes | Yes | Yes |
| OBS on the same computer | Yes | Yes | No |
| vMix | Yes | No, vMix is only for Windows | No |
| Big number for you | In a browser or OBS | In a browser or OBS | Full screen in the app |

On Android, keep the phone on the same Wi-Fi as the clock. A notification shows the number while you use other apps. Keep the phone plugged in with the app open for long streams: the screen stays on, and some phones stop apps left in the background.

### YouTube key

Each person uses their own key. It is free and takes a few minutes, once.

1. Open [console.cloud.google.com](https://console.cloud.google.com/) with your Google account and create a project.
2. In the library, find **YouTube Data API v3** and enable it.
3. In Credentials, create an **API key** and restrict it to that API. Leave application restrictions at None.
4. Paste it into ViewerTick. Do not share it.

### OBS and vMix

Open ViewerTick first, on the same computer. Choose the size and the corner in ViewerTick; they change on air without touching the link.

| | For the audience | Just for you |
|---|---|---|
| OBS | Sources, +, Browser. Paste the link, with the size of your video, for example 1920 x 1080 | Docks, Custom Browser Docks |
| vMix | Add Input, Web Browser. Same size as your video. Then use it as an Overlay | Open the link in a browser, on another screen |

Press **Test** to show 123 for one minute. If you opened OBS or vMix first, refresh the source.

Other software can read `http://127.0.0.1:48765/data.json`.

### Clock

Install AWTRIX NG or AWTRIX 3 on the clock and put it on the same network as your computer or phone. Press **Find**, then **Test**. The number leaves the clock when you stop or close ViewerTick.

## Privacy

There are no accounts, adverts or statistics. ViewerTick talks only to YouTube and to your clock. See [PRIVACY.md](PRIVACY.md).

## Build it yourself

**Windows**, no tools to install. In PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File src\build.ps1
```

With `-Tests` it also builds `tests\tests.exe`. Start `node tests\fake.js` first; it pretends to be YouTube and the clock, both AWTRIX 3 and AWTRIX NG.

**Mac**: `bash src/mac/build.sh`, with Apple's command line tools. **Android**: `bash src/android/build.sh debug`, with the Android SDK and Java 17. Both share the screen and the logic in `src/shared`.

## Licence

[GPL-3.0](LICENSE), with no warranty. Independent project, not affiliated with or endorsed by YouTube, Google, OBS, vMix, Ulanzi or AWTRIX. Names and trademarks belong to their owners. If it helps you, you can [buy me a coffee](https://ko-fi.com/Q8B72CLMP4).

---

## Português

Mostra quantas pessoas estão a ver o seu direto do YouTube: na imagem do **OBS** e do **vMix**, num painel só para si e num relógio **Ulanzi TC001** com o AWTRIX NG ou o AWTRIX 3. Assim já não há sempre alguém a perguntar quantas pessoas estão a ver =) Gratuito, para Windows, Mac e Android.

**É uma versão beta.** O relógio foi testado num Ulanzi TC001 verdadeiro com o AWTRIX NG, a partir do Windows. Com o AWTRIX 3, só com um relógio simulado. A app de Mac já foi usada num Mac verdadeiro. A de Android é nova e ainda só foi experimentada em telemóveis simulados.

1. Descarregue o ficheiro do seu aparelho em [Releases](https://github.com/jferreira482/ViewerTick/releases):
   - **Windows:** `ViewerTick.exe`. Pode aparecer um aviso, porque o ficheiro não está assinado.
   - **Mac:** `ViewerTick-Mac.zip`. Passe a app para Aplicações e abra-a. O macOS bloqueia-a da primeira vez: vá a Definições do Sistema, Privacidade e Segurança, e escolha Abrir mesmo assim.
   - **Android:** `ViewerTick.apk`. O telemóvel pede para autorizar a instalação.
2. Crie a sua chave gratuita em [console.cloud.google.com](https://console.cloud.google.com/): crie um projeto, ative a **YouTube Data API v3** na biblioteca e crie uma **chave de API** restrita a ela. Não a partilhe.
3. Escreva o canal, por exemplo `@omeucanal`, ou cole o link do direto. Com o link, funciona também em diretos não listados e em canais de outras pessoas.
4. Carregue em **Começar** e deixe o programa aberto.

**OBS:** Fontes, +, Browser. **vMix:** Add Input, Web Browser. Cole o link e use o tamanho do seu vídeo, por exemplo 1920 x 1080. Abra o ViewerTick primeiro, no mesmo PC. O tamanho e o canto escolhem-se no programa.

**Android:** serve para o relógio e para ver o número em ecrã inteiro. Não manda o número para o OBS. Em diretos longos, deixe o telemóvel a carregar com a app aberta.

**Relógio:** com o AWTRIX NG ou o AWTRIX 3, tem de estar na mesma rede do PC, Mac ou telemóvel. Carregue em **Procurar** e depois em **Testar**.

Não há contas, anúncios nem estatísticas. [Política de privacidade](PRIVACY.md#português).

---

Made by [Spoon Apps](https://ko-fi.com/spoonapps). Questions / Dúvidas: spoonapps.live@gmail.com
