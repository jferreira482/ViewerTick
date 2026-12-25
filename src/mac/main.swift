// ViewerTick - GPL-3.0. Mac app: a window with the shared screen, and the small local page that OBS reads.
import Cocoa
import Network
import Security
import WebKit

/// Listens on this Mac only. Same addresses as on Windows: /overlay, /panel and /data.json
final class Server {
    private var listener: NWListener?
    private let queue = DispatchQueue(label: "viewertick.server")
    private var json = "[]", page = ""
    func set(_ j: String) { queue.async { self.json = j } }
    func start(port: UInt16, page: String, done: @escaping (Bool) -> Void) {
        self.page = page
        let p = NWParameters.tcp
        p.requiredLocalEndpoint = .hostPort(host: "127.0.0.1", port: NWEndpoint.Port(rawValue: port)!)
        guard let l = try? NWListener(using: p) else { return done(false) }
        listener = l
        var told = false
        l.stateUpdateHandler = { s in
            if told { return }
            switch s {
            case .ready: told = true; DispatchQueue.main.async { done(true) }
            case .failed, .waiting: told = true; l.cancel(); DispatchQueue.main.async { done(false) }
            default: break
            }
        }
        l.newConnectionHandler = { [weak self] c in
            guard let self = self else { return }
            c.start(queue: self.queue); self.read(c, Data())
            self.queue.asyncAfter(deadline: .now() + 5) { c.cancel() }
        }
        l.start(queue: queue)
    }
    private func read(_ c: NWConnection, _ had: Data) {
        c.receive(minimumIncompleteLength: 1, maximumLength: 8192) { d, _, end, err in
            let all = had + (d ?? Data())
            if all.range(of: Data("\r\n\r\n".utf8)) != nil { self.answer(c, all) }
            else if end || err != nil || all.count > 8192 { c.cancel() }
            else { self.read(c, all) }
        }
    }
    private func answer(_ c: NWConnection, _ q: Data) {
        let w = String(decoding: q, as: UTF8.self).split(separator: " ", maxSplits: 2).map(String.init)
        guard w.count > 1 else { return c.cancel() }
        let path = w[1].components(separatedBy: "?")[0]
        var type = "text/html; charset=utf-8", body = "", code = "200 OK"
        if w[0] != "GET" { code = "405 Method Not Allowed" }
        else if path == "/data.json" { type = "application/json; charset=utf-8"; body = json }
        else if path == "/overlay" || path == "/panel" { body = page.replacingOccurrences(of: "{MODE}", with: String(path.dropFirst())) }
        else { code = "404 Not Found" }
        let d = Data(body.utf8)
        let h = "HTTP/1.1 \(code)\r\nContent-Type: \(type)\r\nContent-Length: \(d.count)\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n"
        c.send(content: Data(h.utf8) + d, completion: .contentProcessed { _ in c.cancel() })
    }
}

/// The YouTube key lives in the Mac's Keychain, never in the settings file
enum Keychain {
    static func query(_ name: String) -> [String: Any] {
        [kSecClass as String: kSecClassGenericPassword, kSecAttrService as String: name, kSecAttrAccount as String: "YouTube key"]
    }
    static func load(_ name: String) -> String {
        var q = query(name), o: CFTypeRef?
        q[kSecReturnData as String] = true
        guard SecItemCopyMatching(q as CFDictionary, &o) == errSecSuccess, let d = o as? Data else { return "" }
        return String(decoding: d, as: UTF8.self)
    }
    static func save(_ key: String, _ name: String) {
        if key == load(name) { return }
        SecItemDelete(query(name) as CFDictionary)
        if key.isEmpty { return }
        var q = query(name)
        q[kSecValueData as String] = Data(key.utf8)
        SecItemAdd(q as CFDictionary, nil)
    }
}

final class App: NSObject, NSApplicationDelegate, NSWindowDelegate, WKScriptMessageHandler, WKNavigationDelegate {
    var window: NSWindow!, web: WKWebView!, timer: Timer?, awake: NSObjectProtocol?
    let server = Server()
    let http: URLSession = {
        let c = URLSessionConfiguration.ephemeral
        c.requestCachePolicy = .reloadIgnoringLocalCacheData
        return URLSession(configuration: c)
    }()
    var port: UInt16 = 48765, portOk = false, leaving = false, ready = false, api = "", autostart = false, service = "ViewerTick"
    var folder = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0].appendingPathComponent("ViewerTick")

    func applicationDidFinishLaunching(_ n: Notification) {
        let a = CommandLine.arguments
        for (i, x) in a.enumerated() { // for tests
            let v = i + 1 < a.count ? a[i + 1] : ""
            if x == "--folder" { folder = URL(fileURLWithPath: v); service = "ViewerTick test" }
            if x == "--api" { api = v }
            if x == "--port" { port = UInt16(v) ?? port }
            if x == "--autostart" { autostart = true }
            if x == "--test-key" { Keychain.save(v, "ViewerTick test") }
        }
        menu()
        let cfg = WKWebViewConfiguration()
        cfg.userContentController.add(self, name: "vt")
        cfg.websiteDataStore = .nonPersistent()
        let high = min(800, (NSScreen.main?.visibleFrame.height ?? 840) - 40)
        web = WKWebView(frame: NSRect(x: 0, y: 0, width: 470, height: high), configuration: cfg)
        web.navigationDelegate = self
        web.setValue(false, forKey: "drawsBackground")
        window = NSWindow(contentRect: web.frame, styleMask: [.titled, .closable, .miniaturizable, .resizable], backing: .buffered, defer: false)
        window.title = "ViewerTick"; window.contentView = web; window.delegate = self; window.isReleasedWhenClosed = false
        window.backgroundColor = NSColor(red: 8 / 255, green: 9 / 255, blue: 13 / 255, alpha: 1) // "back" in look.js
        window.appearance = NSAppearance(named: .darkAqua)
        window.contentMinSize = NSSize(width: 380, height: 420)
        window.center(); window.makeKeyAndOrderFront(nil); NSApp.activate(ignoringOtherApps: true)
        let r = Bundle.main.resourceURL!
        let look = (try? String(contentsOf: r.appendingPathComponent("look.js"), encoding: .utf8)) ?? ""
        let page = ((try? String(contentsOf: r.appendingPathComponent("overlay.html"), encoding: .utf8)) ?? "").replacingOccurrences(of: "/*{LOOK}*/", with: look)
        server.start(port: port, page: page) { ok in
            self.portOk = ok
            self.web.loadFileURL(r.appendingPathComponent("app.html"), allowingReadAccessTo: r)
        }
        let t = Timer(timeInterval: 1, repeats: true) { _ in if self.ready && !self.leaving { self.js("vtTick()") } }
        RunLoop.main.add(t, forMode: .common); timer = t
    }
    func js(_ s: String) { web.evaluateJavaScript(s, completionHandler: nil) }

    // Only the app's own page may load here
    func webView(_ w: WKWebView, decidePolicyFor a: WKNavigationAction, decisionHandler d: @escaping (WKNavigationActionPolicy) -> Void) {
        d(a.request.url?.isFileURL == true ? .allow : .cancel)
    }
    func webView(_ w: WKWebView, didFinish n: WKNavigation!) { ready = true }
    func webViewWebContentProcessDidTerminate(_ w: WKWebView) {
        ready = false
        autostart = autostart || awake != nil
        server.set("[{\"viewers\":\"\",\"state\":\"nolink\"}]")
        w.reload()
    }

    func userContentController(_ c: WKUserContentController, didReceive m: WKScriptMessage) {
        guard let s = m.body as? String, let q = (try? JSONSerialization.jsonObject(with: Data(s.utf8))) as? [String: Any],
              let id = q["id"] as? Int, let cmd = q["cmd"] as? String else { return }
        switch cmd {
        case "http": fetch(q) { self.reply(id, $0) }
        case "load":
            let t = (try? String(contentsOf: folder.appendingPathComponent("settings.json"), encoding: .utf8)) ?? ""
            reply(id, ["settings": t, "key": t.isEmpty ? "" : Keychain.load(service), "desk": true, "port": portOk ? Int(port) : 0, "api": api, "autostart": autostart])
        case "save":
            try? FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
            try? (q["settings"] as? String ?? "").write(to: folder.appendingPathComponent("settings.json"), atomically: true, encoding: .utf8)
            Keychain.save(q["key"] as? String ?? "", service)
            reply(id, true)
        case "serve":
            server.set(q["json"] as? String ?? "[]")
            reply(id, true)
        case "live":
            let on = q["on"] as? Bool ?? false // keeps the number moving with the window hidden
            if on && awake == nil { awake = ProcessInfo.processInfo.beginActivity(options: .userInitiated, reason: "Reading the number of viewers") }
            if !on, let x = awake { ProcessInfo.processInfo.endActivity(x); awake = nil }
            reply(id, true)
        case "neighbours": reply(id, neighbours())
        case "open":
            if let t = q["url"] as? String, let u = URL(string: t), u.scheme == "https" { NSWorkspace.shared.open(u) }
            reply(id, true)
        case "copy":
            NSPasteboard.general.clearContents()
            NSPasteboard.general.setString(q["text"] as? String ?? "", forType: .string)
            reply(id, true)
        case "bye":
            if leaving { NSApp.reply(toApplicationShouldTerminate: true) } else { NSApp.terminate(nil) }
        default: reply(id, false)
        }
    }
    func reply(_ id: Int, _ v: Any) {
        guard let d = try? JSONSerialization.data(withJSONObject: [v]) else { return }
        let s = String(decoding: d, as: UTF8.self)
        DispatchQueue.main.async { self.js("vtReply(\(id),\(s)[0])") }
    }
    func fetch(_ q: [String: Any], _ done: @escaping ([String: Any]) -> Void) {
        guard let t = q["url"] as? String, let u = URL(string: t) else { return done(["status": 0, "body": ""]) }
        var r = URLRequest(url: u, timeoutInterval: (q["timeout"] as? Double ?? 12000) / 1000)
        r.httpMethod = q["method"] as? String ?? "GET"
        for (k, v) in q["headers"] as? [String: String] ?? [:] { r.setValue(v, forHTTPHeaderField: k) }
        if let b = q["body"] as? String { r.httpBody = Data(b.utf8) } // POST and PUT
        http.dataTask(with: r) { d, a, _ in
            done(["status": (a as? HTTPURLResponse)?.statusCode ?? 0, "body": d.map { String(decoding: $0, as: UTF8.self) } ?? ""])
        }.resume()
    }
    /// The other addresses of the private home networks this Mac is on
    func neighbours() -> [String] {
        var l = [String](), p: UnsafeMutablePointer<ifaddrs>?
        guard getifaddrs(&p) == 0 else { return l }
        defer { freeifaddrs(p) }
        var i = p
        while let x = i?.pointee {
            i = x.ifa_next
            let flags = Int32(x.ifa_flags)
            guard let s = x.ifa_addr, s.pointee.sa_family == UInt8(AF_INET), flags & IFF_UP != 0, flags & (IFF_LOOPBACK | IFF_POINTOPOINT) == 0 else { continue }
            var h = [CChar](repeating: 0, count: Int(NI_MAXHOST))
            guard getnameinfo(s, socklen_t(s.pointee.sa_len), &h, socklen_t(h.count), nil, 0, NI_NUMERICHOST) == 0 else { continue }
            let b = String(cString: h).split(separator: ".").compactMap { Int($0) }
            guard b.count == 4 else { continue }
            let home = b[0] == 10 || (b[0] == 192 && b[1] == 168) || (b[0] == 172 && b[1] >= 16 && b[1] < 32)
            if !home { continue }
            for n in 1..<255 where n != b[3] {
                let ip = "\(b[0]).\(b[1]).\(b[2]).\(n)"
                if !l.contains(ip) { l.append(ip) }
            }
        }
        return l
    }

    func windowShouldClose(_ w: NSWindow) -> Bool { NSApp.terminate(nil); return false }
    func applicationShouldHandleReopen(_ a: NSApplication, hasVisibleWindows v: Bool) -> Bool { window.makeKeyAndOrderFront(nil); return true }
    /// Takes the number off the clock before leaving
    func applicationShouldTerminate(_ a: NSApplication) -> NSApplication.TerminateReply {
        if leaving || !ready { return .terminateNow }
        leaving = true; js("vtClose()"); window.orderOut(nil)
        let t = Timer(timeInterval: 4, repeats: false) { _ in NSApp.reply(toApplicationShouldTerminate: true) }
        RunLoop.main.add(t, forMode: .common)
        return .terminateLater
    }
    func menu() { // without an Edit menu, Cmd+V would not work
        let m = NSMenu(), pt = Locale.preferredLanguages.first?.hasPrefix("pt") == true
        func add(_ title: String, _ items: [(String, Selector, String)]) {
            let i = NSMenuItem(), s = NSMenu(title: title)
            for x in items { s.addItem(withTitle: x.0, action: x.1, keyEquivalent: x.2) }
            i.submenu = s; m.addItem(i)
        }
        add("ViewerTick", [
            (pt ? "Acerca do ViewerTick" : "About ViewerTick", #selector(NSApplication.orderFrontStandardAboutPanel(_:)), ""),
            (pt ? "Ocultar" : "Hide", #selector(NSApplication.hide(_:)), "h"),
            (pt ? "Sair" : "Quit", #selector(NSApplication.terminate(_:)), "q")])
        add(pt ? "Editar" : "Edit", [
            (pt ? "Cortar" : "Cut", #selector(NSText.cut(_:)), "x"), (pt ? "Copiar" : "Copy", #selector(NSText.copy(_:)), "c"),
            (pt ? "Colar" : "Paste", #selector(NSText.paste(_:)), "v"), (pt ? "Selecionar tudo" : "Select All", #selector(NSText.selectAll(_:)), "a")])
        add(pt ? "Janela" : "Window", [
            (pt ? "Minimizar" : "Minimise", #selector(NSWindow.performMiniaturize(_:)), "m"),
            (pt ? "Fechar" : "Close", #selector(NSWindow.performClose(_:)), "w")])
        NSApp.mainMenu = m
    }
}
let app = NSApplication.shared, delegate = App()
app.setActivationPolicy(.regular)
app.delegate = delegate
app.run()
