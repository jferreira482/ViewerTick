# Notas para quem mexe no código

Página curta para que as próximas mudanças sejam rápidas e seguras. O README é para quem usa a app; esta página é para quem a muda.

## Onde está cada coisa

| Ficheiro | O que é |
|---|---|
| `src/shared/look.js` | **Textos (inglês e português), cores e letras LED.** Mude aqui e muda em todas as apps. |
| `src/shared/core.js` | Lógica do Mac e do Android: YouTube, relógio AWTRIX 3 e AWTRIX NG. |
| `src/Core.cs` | A mesma lógica, para o Windows. Uma mudança num tem de ir para o outro. |
| `src/shared/app.html`, `app.js` | Janela do Mac e do Android. |
| `src/App.cs` | Janela do Windows (WinForms). Lê o `look.js`, que vai dentro do programa. |
| `src/overlay.html` | Imagem para o OBS e o vMix (`/overlay`) e painel grande (`/panel`). O servidor troca `/*{LOOK}*/` pelo `look.js`. |
| `src/Server.cs`, `src/mac/main.swift` | Servidores da imagem, em `127.0.0.1:48765`. |
| `tests/cases.json` | Casos de teste lidos pelos testes do Windows e pelos do Mac e Android. |

## Mudar um texto ou uma cor

1. Abra `src/shared/look.js` e mude o texto em `texts` (`["inglês", "português"]`) ou a cor em `colors`.
2. A parte entre `window.VT_LOOK =` e `// ---- end of data ----` tem de ser **JSON simples**: aspas duplas, sem vírgula no fim e sem comentários. O Windows lê-a assim.
3. Corra `node tests/core.test.js`. O teste confirma que o JSON está certo, que cada texto existe nas duas línguas e que nenhuma app pede um texto que não exista.

Há dois sítios onde a cor de fundo também está escrita, porque são lidos antes da página: `src/android/res/values/styles.xml` e `src/mac/main.swift`. Ambos têm um comentário `"back" in look.js`.

## Testar

```
cd tests && node fake.js &      # YouTube e relógios a fingir, portas 8141 (AWTRIX 3) e 8142 (AWTRIX NG)
node tests/core.test.js         # lógica do Mac e do Android, e o look.js
node tests/visual.js            # janelas e imagem do OBS num browser; imagens em build/visual
```

- No Windows: `src\build.ps1 -Tests` e depois `tests\tests.exe`, com o `fake.js` a correr.
- `visual.js` precisa do Playwright (`npm i playwright`). Se não estiver instalado, avisa e não falha.
- A chave de teste que o `fake.js` aceita é `boa`. `ma`, `quota` e `desligada` dão os erros. Nunca use uma chave verdadeira nos testes.
- Para acrescentar um caso, por exemplo um novo tipo de link do YouTube, ponha-o em `tests/cases.json`: os dois testes passam a verificá-lo.

## GitHub

- **Ramo `test`:** um push corre `apps.yml` (Mac, Android no emulador e as janelas no browser). Os resultados vão para o ramo `test-results`.
- **Publicar:** em Actions, "Release", "Run workflow", com a versão (por exemplo `v0.9.4-beta`). Também corre com uma tag `v*`.
- **Android:** a app tem de ser assinada com a chave `key.pem`, que está só no PC do autor e nunca vai para o GitHub. Sem a app assinada, a release sai só com Windows e Mac.
- Antes de publicar, suba a versão em `src/App.cs` (AssemblyVersion), `src/android/AndroidManifest.xml` (versionCode e versionName) e `src/mac/Info.plist`, e atualize `.github/release-notes.md`.

## Relógio

- **AWTRIX 3:** `POST /api/custom?name=viewertick`, tempos em segundos e desenho com objetos (`{"dt":[x,y,"texto","#cor"]}`).
- **AWTRIX NG:** `PUT /api/v1/apps/pushed/viewertick`, tempos em milissegundos (`durationMs`, `lifetimeMs`) e desenho com listas (`["text",x,y,"texto","#cor"]`). Recusa com 422 qualquer campo que não conheça.
- A app descobre qual é com `/api/v1/version` e guarda a resposta para cada endereço.
- O ecrã tem 32 × 8 pixéis. Números grandes encurtam: 123456 aparece como `123K`.

## Ideias para depois

- Mostrar o número também no ícone da barra de tarefas do Windows.
- Escolher a cor do número no relógio.
- Um gráfico pequeno das últimas horas do direto, só na app.
- No painel grande, mostrar há quanto tempo o direto começou.
- Testes da janela do Windows por imagem, como os do `visual.js`.
