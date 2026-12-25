// ViewerTick - GPL-3.0. The look in one place: colours, the LED letters and every text of the screens, in English and Portuguese.
// Read by the Mac and Android screen (app.html), by the picture for OBS and vMix (overlay.html, filled in by the app that serves it)
// and by the Windows window (App.cs). The object below, up to the end marker, must stay plain JSON, because Windows reads it as such.
window.VT_LOOK = {
"colors": { "back": "#08090d", "card": "#0f1117", "field": "#1a1d26", "line": "#262a35", "edge": "#3a3f4d", "ink": "#f3f4f8", "soft": "#a3aab8", "dim": "#5a606c",
  "tally": "#ff3b30", "amber": "#ffb020", "bad": "#ff8a7a", "blue": "#8fb4ff", "ok": "#38d27a" },
"led": { "0": "01110100011001110101110011000101110", "1": "00100011000010000100001000010001110", "2": "01110100010000100010001000100011111",
  "3": "11111000100010000010000011000101110", "4": "00010001100101010010111110001000010", "5": "11111100001111000001000011000101110",
  "6": "00110010001000011110100011000101110", "7": "11111000010001000100010000100001000", "8": "01110100011000101110100011000101110",
  "9": "01110100011000101111000010001001100", "-": "00000000000000011111000000000000000", "K": "10001100101010011000101001001010001",
  "M": "10001110111010110101100011000110001" },
"texts": {
  "consentTitle": ["Before you start", "Antes de começar"],
  "consent1": ["ViewerTick uses YouTube API Services to read how many people are watching a stream.", "O ViewerTick usa os YouTube API Services para saber quantas pessoas estão a ver um direto."],
  "consent2": ["It sends YouTube your key and the channel or stream you type. Your settings stay on this device, with the key encrypted. There are no accounts, adverts or statistics, and nothing is sent to the author.", "Envia ao YouTube a sua chave e o canal ou direto que escrever. As definições ficam neste aparelho, com a chave encriptada. Não há contas, anúncios nem estatísticas, e nada é enviado ao autor."],
  "consent3": ["By using ViewerTick you agree to its privacy policy and to the YouTube Terms of Service.", "Ao usar o ViewerTick, aceita a política de privacidade dele e os Termos de Serviço do YouTube."],
  "privacyFull": ["ViewerTick privacy", "Privacidade do ViewerTick"], "google": ["Google Privacy", "Privacidade da Google"],
  "agree": ["I agree", "Aceito"], "close": ["Close", "Fechar"],
  "lang": ["Português", "English"],
  "stIdle": ["Ready to start", "Pronto para começar"], "stConnecting": ["Connecting…", "A ligar…"], "stWaiting": ["Waiting for the stream", "À espera do direto"],
  "stNoCount": ["Live · no number from YouTube", "Em direto · o YouTube não mandou número"], "stLive": ["Live · updated ", "Em direto · atualizado às "],
  "stError": ["Needs your attention", "Precisa da sua atenção"], "stNoLink": ["No connection to YouTube", "Sem ligação ao YouTube"], "stStopped": ["Stopped", "Parado"],
  "watching": ["people watching on YouTube", "pessoas a ver no YouTube"], "notLive": ["not live now", "sem direto agora"],
  "stepKey": ["YouTube key", "Chave do YouTube"], "keyHelp": ["How to get one, free (5 min)", "Como criar uma, grátis (5 min)"], "keyHint": ["Paste the key here", "Cole aqui a chave"],
  "stepChannel": ["Channel or stream link", "Canal ou link do direto"], "channelHint": ["@mychannel or youtube.com/live/…", "@omeucanal ou youtube.com/live/…"],
  "stepClock": ["Ulanzi clock (optional)", "Relógio Ulanzi (opcional)"], "clockHint": ["e.g. 192.168.1.40", "p. ex. 192.168.1.40"],
  "find": ["Find", "Procurar"], "test": ["Test", "Testar"], "only": ["While live, the clock shows only this number", "Durante o direto, o relógio mostra só este número"],
  "pictureWin": ["Picture in OBS and vMix", "Imagem no OBS e vMix"], "pictureMac": ["Picture in OBS", "Imagem no OBS"],
  "small": ["Small", "Pequeno"], "medium": ["Medium", "Médio"], "large": ["Large", "Grande"], "size": ["Size", "Tamanho"], "corner": ["Corner", "Canto"],
  "tl": ["Top left", "Em cima, à esquerda"], "tr": ["Top right", "Em cima, à direita"], "bl": ["Bottom left", "Em baixo, à esquerda"], "br": ["Bottom right", "Em baixo, à direita"],
  "copyPicture": ["Copy link for the picture", "Copiar link para a imagem"], "copyPanel": ["Copy link just for me", "Copiar link só para mim"],
  "start": ["Start", "Começar"], "stop": ["Stop", "Parar"], "fullScreen": ["Number in full screen", "Número em ecrã inteiro"],
  "summary": ["Watching ", "A seguir "], "summaryClock": [" · clock ", " · relógio "],
  "fillIn": ["Fill in the key and the channel, then press Start.", "Preencha a chave e o canal e carregue em Começar."],
  "missing": ["The channel or the key is missing.", "Falta o canal ou a chave."], "stopped": ["Stopped.", "Parado."],
  "waitingChecked": ["Waiting for the stream to start. Last checked at ", "À espera que o direto comece. Última verificação às "],
  "liveNoCount": ["Live, but YouTube sent no number. Either nobody is watching yet or the count is hidden.", "Em direto, mas o YouTube não mandou número. Ou ninguém está a ver, ou a contagem está escondida."],
  "liveUpdated": ["Live. Updated at ", "Em direto. Atualizado às "], "error": ["Error: ", "Erro: "],
  "portTakenWin": ["ViewerTick, or another program on the same port, is already open. Close it so OBS and vMix get the number from here.", "O ViewerTick, ou outro programa na mesma porta, já está aberto. Feche-o para o OBS e o vMix receberem o número daqui."],
  "portTakenMac": ["ViewerTick, or another program on the same port, is already open. Close it so OBS gets the number from here.", "O ViewerTick, ou outro programa na mesma porta, já está aberto. Feche-o para o OBS receber o número daqui."],
  "testWin": ["OBS and vMix show 123 for one minute.", "O OBS e o vMix mostram 123 durante um minuto."], "testMac": ["OBS shows 123 for one minute.", "O OBS mostra 123 durante um minuto."],
  "sentWin": ["Sent 123 to the clock, OBS and vMix.", "Enviei 123 para o relógio, o OBS e o vMix."], "sentMac": ["Sent 123 to the clock and OBS.", "Enviei 123 para o relógio e o OBS."],
  "sentPhone": ["Sent 123 to the clock.", "Enviei 123 para o relógio."],
  "typeIp": ["Type the clock's IP address or press Find.", "Escreva o endereço IP do relógio ou carregue em Procurar."],
  "looking": ["Looking for the clock on your network…", "A procurar o relógio na sua rede…"],
  "notFound": ["Clock not found. Type the IP address it shows when it starts.", "Não encontrei o relógio. Escreva o IP que ele mostra ao ligar."], "found": ["Found: ", "Encontrei: "],
  "copiedPictureWin": ["Link copied. In OBS add a Browser source, in vMix a Web Browser input. Use the size of your video, for example 1920 x 1080.", "Link copiado. No OBS junte uma fonte Browser, no vMix um input Web Browser. Use o tamanho do seu vídeo, por exemplo 1920 x 1080."],
  "copiedPictureMac": ["Link copied. In OBS add a Browser source, with the size of your video, for example 1920 x 1080.", "Link copiado. No OBS junte uma fonte Browser, com o tamanho do seu vídeo, por exemplo 1920 x 1080."],
  "copiedPanel": ["Link copied. In OBS use Docks, Custom Browser Docks. Only you see this number.", "Link copiado. No OBS use Docas, Docas de browser personalizadas. Só você vê este número."],
  "notCopied": ["Could not copy. The link is ", "Não consegui copiar. O link é "],
  "noteWaiting": ["Waiting for the stream to start", "À espera que o direto comece"], "noteLiveNoCount": ["Live, no number from YouTube", "Em direto, o YouTube não mandou número"], "noteWatching": ["watching on YouTube", "a ver no YouTube"],
  "privacy": ["Privacy", "Privacidade"], "terms": ["YouTube Terms", "Termos do YouTube"], "releases": ["New versions", "Versões novas"], "coffee": ["Buy me a coffee", "Pagar um café"],
  "oStopped": ["Stopped", "Parado"], "oOffline": ["Not live", "Sem direto"], "oNoCount": ["No count from YouTube", "O YouTube não mandou número"],
  "oNoLink": ["No connection to YouTube", "Sem ligação ao YouTube"], "oLive": ["watching on YouTube", "a ver no YouTube"], "oTest": ["test", "teste"],
  "oClosed": ["ViewerTick is closed", "O ViewerTick está fechado"], "oWait": ["Connecting", "A ligar"], "oBadge": ["LIVE", "DIRETO"]
}
};
// ---- end of data ----

/** A text in the language chosen: VT_L('start', true) */
window.VT_L = (k, pt) => (VT_LOOK.texts[k] || [k, k])[pt ? 1 : 0];

/** Draws text in 5 x 7 LED dots, like the clock, inside an <svg>. Unknown characters are left out; spaces and separators become a small gap */
window.VT_LED = (svg, text, color) => {
  const font = VT_LOOK.led; let x = 0, on = '', off = '';
  for (const ch of String(text).replace('–', '-')) {
    const g = font[ch];
    if (!g) { if (/[\s.,\u202f\u00a0]/.test(ch)) x += 2; continue; }
    for (let i = 0; i < 35; i++) { const c = `<circle cx="${x + i % 5 + .5}" cy="${Math.floor(i / 5) + .5}" r=".46"/>`; if (g[i] === '1') on += c; else off += c; }
    x += 6;
  }
  svg.setAttribute('viewBox', `-.5 -.5 ${Math.max(1, x - 1) + 1} 8`);
  svg.innerHTML = `<g fill="#ffffff09">${off}</g><g fill="${color || '#fff'}">${on}</g>`;
};
