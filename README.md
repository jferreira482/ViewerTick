# ViewerTick

Shows how many people are watching your YouTube live stream, right now, in three places:

- on the picture, in **OBS** and **vMix**;
- on a big panel that only you see;
- on an **Ulanzi TC001** pixel clock running [AWTRIX 3](https://github.com/Blueforcer/awtrix3).

No more "how many people are watching?" every five minutes =)

Free, for Windows 10 and 11, one small file, nothing to install. In English and Portuguese. [Português, mais abaixo](#português).

<p><img src="docs/window.png" width="420" alt="ViewerTick window with 139 people watching, the channel, the key, the clock and the OBS and vMix options"></p>

<p><img src="docs/overlay.png" width="420" alt="The number as it appears on the picture: a pixel eye, the word LIVE and 139 watching on YouTube"></p>

**This is a beta.** What has been checked so far:

| Part | State |
|---|---|
| OBS and vMix | Tested with both |
| Reading YouTube | Used with a real stream |
| Clock | **Not tested on a real clock yet**, only with a pretend one |

## Start

1. Download `ViewerTick.exe` from [Releases](https://github.com/jferreira482/ViewerTick/releases) and open it. The file is not signed, so Windows may show a warning.
2. Paste your [YouTube key](#youtube-key).
3. Type the channel, for example `@mychannel`, or paste the stream link. The link also works for unlisted streams and for other people's channels.
4. Press **Start** and leave ViewerTick open.

The number changes every 30 seconds. `--` means YouTube sent no number: nobody is watching yet, or the count is hidden. Private streams cannot be read.

### YouTube key

Each person uses their own key. It is free and takes a few minutes, once.

1. Open [console.cloud.google.com](https://console.cloud.google.com/) with your Google account and create a project.
2. In the library, find **YouTube Data API v3** and enable it.
3. In Credentials, create an **API key** and restrict it to that API. Leave application restrictions at None.
4. Paste it into ViewerTick. Do not share it.

### OBS and vMix

Open ViewerTick first, on the same PC. Choose the size and the corner in ViewerTick; they change on air without touching the link.

| | For the audience | Just for you |
|---|---|---|
| OBS | Sources, +, Browser. Paste the link, with the size of your video, for example 1920 x 1080 | Docks, Custom Browser Docks |
| vMix | Add Input, Web Browser. Same size as your video. Then use it as an Overlay | Open the link in a browser, on another screen |

Press **Test** to show 123 for one minute. If you opened OBS or vMix first, refresh the source.

Other software can read `http://127.0.0.1:48765/data.json`.

### Clock

Install AWTRIX 3 on the clock and put it on the same network as the PC. Press **Find**, then **Test**. The number leaves the clock when you stop or close ViewerTick.

## Privacy

There are no accounts, adverts or statistics. ViewerTick talks only to YouTube and to your clock. See [PRIVACY.md](PRIVACY.md).

## Build it yourself

No tools to install. In PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File src\build.ps1
```

With `-Tests` it also builds `tests\tests.exe`. Start `node tests\fake.js` first; it pretends to be YouTube and the clock.

## Licence

[GPL-3.0](LICENSE), with no warranty. Independent project, not affiliated with or endorsed by YouTube, Google, OBS, vMix, Ulanzi or AWTRIX. Names and trademarks belong to their owners. If it helps you, you can [buy me a coffee](https://ko-fi.com/Q8B72CLMP4).

---

## Português

Mostra quantas pessoas estão a ver o seu direto do YouTube: na imagem do **OBS** e do **vMix**, num painel só para si e num relógio **Ulanzi TC001** com o AWTRIX 3. Assim já não há sempre alguém a perguntar quantas pessoas estão a ver =) Gratuito, para Windows 10 e 11, sem instalação.

**É uma versão beta.** O relógio ainda não foi testado a sério, só com um simulado.

1. Descarregue o `ViewerTick.exe` em [Releases](https://github.com/jferreira482/ViewerTick/releases). Não está assinado, por isso o Windows pode mostrar um aviso.
2. Crie a sua chave gratuita em [console.cloud.google.com](https://console.cloud.google.com/): crie um projeto, ative a **YouTube Data API v3** na biblioteca e crie uma **chave de API** restrita a ela. Não a partilhe.
3. Escreva o canal, por exemplo `@omeucanal`, ou cole o link do direto. Com o link, funciona também em diretos não listados e em canais de outras pessoas.
4. Carregue em **Começar** e deixe o programa aberto.

**OBS:** Fontes, +, Browser. **vMix:** Add Input, Web Browser. Cole o link e use o tamanho do seu vídeo, por exemplo 1920 x 1080. Abra o ViewerTick primeiro, no mesmo PC. O tamanho e o canto escolhem-se no programa.

**Relógio:** tem de estar na mesma rede do PC. Carregue em **Procurar** e depois em **Testar**.

Não há contas, anúncios nem estatísticas. [Política de privacidade](PRIVACY.md#português).
