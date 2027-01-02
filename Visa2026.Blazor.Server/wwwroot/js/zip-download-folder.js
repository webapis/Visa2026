(function () {
    "use strict";

    window.visaZipDownload = window.visaZipDownload || {};

    var DB_NAME = "visa2026-zip-download";
    var DB_STORE = "handles";
    var HANDLE_KEY = "directory";
    var NAME_KEY = "visa.zipDownload.folderName";
    var PICKER_ID = "visa2026-zip-download";
    var _memoryHandle = null;
    var _busy = false;
    var _lastStatus = "";

    loadHandle().then(function (handle) {
        if (handle) {
            _memoryHandle = handle;
            rememberFolderName(handle.name || "");
        }
    }).catch(function () {
        // IndexedDB is unavailable; ZIP stays on the browser download path.
    });

    function canPickFolder() {
        return window.isSecureContext && typeof window.showDirectoryPicker === "function";
    }

    function rememberFolderName(name) {
        try {
            if (name) {
                localStorage.setItem(NAME_KEY, name);
            } else {
                localStorage.removeItem(NAME_KEY);
            }
        } catch (e) {
            // localStorage can be blocked; the handle still works for this page.
        }
    }

    function openDb() {
        return new Promise(function (resolve, reject) {
            var request = indexedDB.open(DB_NAME, 1);
            request.onupgradeneeded = function () {
                if (!request.result.objectStoreNames.contains(DB_STORE)) {
                    request.result.createObjectStore(DB_STORE);
                }
            };
            request.onsuccess = function () { resolve(request.result); };
            request.onerror = function () { reject(request.error); };
        });
    }

    async function saveHandle(handle) {
        var db = await openDb();
        await new Promise(function (resolve, reject) {
            var tx = db.transaction(DB_STORE, "readwrite");
            tx.objectStore(DB_STORE).put(handle, HANDLE_KEY);
            tx.oncomplete = function () { resolve(); };
            tx.onerror = function () { reject(tx.error); };
        });
        db.close();
    }

    async function loadHandle() {
        var db = await openDb();
        var handle = await new Promise(function (resolve, reject) {
            var tx = db.transaction(DB_STORE, "readonly");
            var request = tx.objectStore(DB_STORE).get(HANDLE_KEY);
            request.onsuccess = function () { resolve(request.result || null); };
            request.onerror = function () { reject(request.error); };
        });
        db.close();
        return handle;
    }

    async function grantedHandle(allowPrompt) {
        var handle = _memoryHandle;
        if (!handle) {
            try {
                handle = await loadHandle();
                _memoryHandle = handle;
            } catch (e) {
                handle = null;
            }
        }

        if (!handle) {
            return null;
        }

        if (!handle.queryPermission) {
            return handle;
        }

        var current = await handle.queryPermission({ mode: "readwrite" });
        if (current === "granted") {
            return handle;
        }

        if (allowPrompt && current === "prompt" && handle.requestPermission) {
            var requested = await handle.requestPermission({ mode: "readwrite" });
            if (requested === "granted") {
                return handle;
            }
        }

        return null;
    }

    function fileNameFromDisposition(header, fallback) {
        if (!header) {
            return fallback;
        }

        var star = /filename\*\s*=\s*UTF-8''([^;]+)/i.exec(header);
        if (star && star[1]) {
            try {
                return decodeURIComponent(star[1].trim().replace(/^"|"$/g, ""));
            } catch (e) {
                // Fall through to the plain filename.
            }
        }

        var plain = /filename\s*=\s*("([^"]+)"|([^;]+))/i.exec(header);
        if (plain) {
            return (plain[2] || plain[3] || "").trim() || fallback;
        }

        return fallback;
    }

    function safeFileName(name) {
        var cleaned = String(name || "Reports.zip").replace(/[\\\/:*?"<>|]/g, "_").trim();
        return cleaned || "Reports.zip";
    }

    function triggerBrowserDownload(blob, fileName) {
        var url = URL.createObjectURL(blob);
        var link = document.createElement("a");
        link.href = url;
        link.download = fileName;
        document.body.appendChild(link);
        link.click();
        document.body.removeChild(link);
        setTimeout(function () {
            URL.revokeObjectURL(url);
        }, 1000);
    }

    async function writeBlob(dirHandle, fileName, blob) {
        var fileHandle = await dirHandle.getFileHandle(fileName, { create: true });
        var writable = await fileHandle.createWritable();
        await writable.write(blob);
        await writable.close();
    }

    function toastRoot(node) {
        return node && node.closest ? node.closest(".pdf-batch-toast") : null;
    }

    function setStatus(root, text) {
        _lastStatus = text || "";
        if (!root) {
            return;
        }

        var status = root.querySelector("[data-visa-zip-status]");
        if (status) {
            status.textContent = _lastStatus;
        }
    }

    function folderCaption(root, folderName) {
        if (!root) {
            return folderName || "";
        }

        if (folderName) {
            var named = root.getAttribute("data-visa-zip-folder-named") || "{0}";
            return named.replace("{0}", folderName);
        }

        return root.getAttribute("data-visa-zip-folder-browser") || "";
    }

    function messageFromAnyRoot(attributeName) {
        var roots = document.querySelectorAll("[data-visa-zip-root], .pdf-batch-toast");
        for (var i = 0; i < roots.length; i++) {
            var value = roots[i].getAttribute(attributeName);
            if (value) {
                return value;
            }
        }

        return "";
    }

    function refreshFolderLabels() {
        var name = window.visaZipDownload.getFolderName();
        var roots = document.querySelectorAll("[data-visa-zip-root], .pdf-batch-toast");
        for (var i = 0; i < roots.length; i++) {
            var label = roots[i].querySelector("[data-visa-zip-folder]");
            if (label) {
                label.textContent = folderCaption(roots[i], name);
            }

            var choose = roots[i].querySelector("[data-visa-zip-choose]");
            if (choose) {
                choose.hidden = !canPickFolder();
            }

            var status = roots[i].querySelector("[data-visa-zip-status]");
            if (status && _lastStatus) {
                status.textContent = _lastStatus;
            }
        }
    }

    window.visaZipDownload.canPickFolder = function () {
        return canPickFolder();
    };

    window.visaZipDownload.getFolderName = function () {
        try {
            return localStorage.getItem(NAME_KEY) || "";
        } catch (e) {
            return (_memoryHandle && _memoryHandle.name) || "";
        }
    };

    window.visaZipDownload.getLastStatus = function () {
        return _lastStatus || "";
    };

    window.visaZipDownload.refreshFolderLabels = function () {
        refreshFolderLabels();
    };

    window.visaZipDownload.chooseFolderFromClick = async function (event) {
        if (event) {
            event.preventDefault();
            event.stopPropagation();
        }

        if (!canPickFolder()) {
            return;
        }

        try {
            var handle = await window.showDirectoryPicker({
                id: PICKER_ID,
                mode: "readwrite"
            });
            _memoryHandle = handle;
            await saveHandle(handle);
            rememberFolderName(handle.name || "");
            refreshFolderLabels();
        } catch (e) {
            if (e && e.name === "AbortError") {
                return;
            }
        }
    };

    window.visaZipDownload.saveFromClick = async function (event) {
        if (event) {
            event.preventDefault();
            event.stopPropagation();
        }

        var button = event && (event.currentTarget || event.target);
        if (button && button.getAttribute && !button.getAttribute("data-visa-zip-url") && button.closest) {
            button = button.closest("[data-visa-zip-url]");
        }

        var url = button && button.getAttribute ? button.getAttribute("data-visa-zip-url") : "";
        var root = toastRoot(button);
        if (!url || _busy) {
            return;
        }

        _busy = true;
        if (button) {
            button.disabled = true;
        }

        try {
            // Ask for folder permission while the click gesture is still active.
            var handle = null;
            try {
                handle = await grantedHandle(true);
            } catch (e) {
                handle = null;
            }

            var resp = await fetch(url, { credentials: "include" });
            if (!resp.ok) {
                throw new Error("download failed");
            }

            var blob = await resp.blob();
            var fileName = safeFileName(fileNameFromDisposition(
                resp.headers.get("Content-Disposition"),
                "Reports.zip"));

            if (handle) {
                try {
                    await writeBlob(handle, fileName, blob);
                    var savedFolder = root
                        ? (root.getAttribute("data-visa-zip-saved-folder") || "{0}").replace("{0}", handle.name || "")
                        : (handle.name || "");
                    setStatus(root, savedFolder);
                    return;
                } catch (e) {
                    // Fall back to the browser download if the folder write fails.
                }
            }

            triggerBrowserDownload(blob, fileName);
            setStatus(root, root ? (root.getAttribute("data-visa-zip-saved-browser") || "") : "");
        } catch (e) {
            setStatus(root, root ? (root.getAttribute("data-visa-zip-failed") || "") : "");
        } finally {
            _busy = false;
            if (button) {
                button.disabled = false;
            }
        }
    };

    window.visaZipDownload.saveBytes = async function (fileName, contentType, bytes) {
        var name = safeFileName(fileName);
        var payload = bytes instanceof Uint8Array ? bytes : new Uint8Array(bytes || []);
        var blob = new Blob([payload], { type: contentType || "application/octet-stream" });
        var handle = null;
        try {
            handle = await grantedHandle(false);
        } catch (e) {
            handle = null;
        }

        if (handle) {
            try {
                await writeBlob(handle, name, blob);
                _lastStatus = (messageFromAnyRoot("data-visa-zip-saved-folder") || "{0}").replace("{0}", handle.name || "");
                refreshFolderLabels();
                return "folder";
            } catch (e) {
                // Fall back to the browser download if the folder write fails.
            }
        }

        triggerBrowserDownload(blob, name);
        _lastStatus = messageFromAnyRoot("data-visa-zip-saved-browser");
        refreshFolderLabels();
        return "browser";
    };
})();