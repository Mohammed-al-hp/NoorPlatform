/* منصة نور — التطبيق المثبّت (PWA): التسجيل، التثبيت، والتحديث */
(function (global) {
    'use strict';
    const DISMISS_KEY = 'noor_install_dismissed';
    const DISMISS_DAYS = 14;
    let deferredPrompt = null;
    let hideTimer = null;
    let cardKind = '';

    const isInstalled = () => matchMedia('(display-mode: standalone)').matches || navigator.standalone === true;
    // آيباد الحديث يعرّف نفسه كجهاز ماك، ويُميَّز بشاشة اللمس
    const isIos = () => /iphone|ipad|ipod/i.test(navigator.userAgent) ||
        (navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1);
    const icon = (name, size) => global.Icon ? global.Icon(name, { size: size || 18 }) : '';

    function recentlyDismissed() {
        try { return Date.now() - Number(localStorage.getItem(DISMISS_KEY) || 0) < DISMISS_DAYS * 864e5; }
        catch { return false; }
    }

    function removeCard() { document.getElementById('pwaCard')?.remove(); }

    /** بطاقة واحدة أسفل الشاشة: إما دعوة للتثبيت أو إشعار تحديث. */
    function showCard({ title, text, action, onAction, onClose }) {
        removeCard();
        const card = document.createElement('div');
        card.id = 'pwaCard';
        card.className = 'pwa-card';
        card.setAttribute('role', 'status');
        card.innerHTML = `<img src="/icon-192.png" alt="">
            <div class="pwa-card-text"><strong>${title}</strong>${text}</div>
            ${action ? `<button type="button" class="btn btn-primary">${action}</button>` : ''}
            <button type="button" class="pwa-card-close" aria-label="إغلاق">${icon('x')}</button>`;
        card.querySelector('.btn')?.addEventListener('click', onAction);
        card.querySelector('.pwa-card-close').addEventListener('click', () => { removeCard(); onClose?.(); });
        document.body.appendChild(card);
    }

    function rememberDismissal() {
        try { localStorage.setItem(DISMISS_KEY, String(Date.now())); } catch { /* التخزين معطّل */ }
    }

    function showInstallCard() {
        if (isInstalled()) return;
        // تختفي وحدها؛ ويبقى «تثبيت التطبيق» في قائمة الحساب
        clearTimeout(hideTimer);
        hideTimer = setTimeout(() => { if (cardKind === 'install') removeCard(); }, 20000);
        cardKind = 'install';
        if (deferredPrompt) {
            showCard({
                title: 'تثبيت منصة نور', text: 'افتحها من شاشة هاتفك كأي تطبيق',
                action: 'تثبيت', onAction: installPWA, onClose: rememberDismissal
            });
        } else if (isIos()) {
            showCard({
                title: 'تثبيت منصة نور',
                text: 'اضغط زر المشاركة في المتصفح، ثم «إضافة إلى الشاشة الرئيسية»',
                onClose: rememberDismissal
            });
        }
    }

    async function installPWA() {
        if (!deferredPrompt) { showInstallCard(); return; }
        const prompt = deferredPrompt;
        deferredPrompt = null; // المتصفح يسمح باستعماله مرة واحدة
        removeCard();
        prompt.prompt();
        const { outcome } = await prompt.userChoice;
        if (outcome !== 'accepted') rememberDismissal();
    }

    global.addEventListener('beforeinstallprompt', e => {
        e.preventDefault();
        deferredPrompt = e;
        if (!recentlyDismissed() && cardKind !== 'update') showInstallCard();
    });
    global.addEventListener('appinstalled', () => {
        deferredPrompt = null;
        removeCard();
        global.showToast?.('تم تثبيت منصة نور على جهازك', 'success');
    });
    global.addEventListener('load', () => {
        if (isIos() && !isInstalled() && !recentlyDismissed()) setTimeout(showInstallCard, 2500);
    });

    // ─── التحديث: النسخة الجديدة تنتظر موافقة المستخدم حتى لا تضيع بيانات يكتبها ───
    function offerUpdate(worker) {
        cardKind = 'update';
        showCard({
            title: 'يتوفر تحديث للمنصة', text: 'احفظ ما تكتبه قبل التحديث',
            action: 'تحديث الآن',
            onAction: () => {
                navigator.serviceWorker.addEventListener('controllerchange', () => location.reload(), { once: true });
                worker.postMessage({ type: 'SKIP_WAITING' });
            }
        });
    }

    if ('serviceWorker' in navigator) {
        navigator.serviceWorker.register('/sw.js', { updateViaCache: 'none' }).then(reg => {
            if (reg.waiting && navigator.serviceWorker.controller) offerUpdate(reg.waiting);
            reg.addEventListener('updatefound', () => {
                const worker = reg.installing;
                worker?.addEventListener('statechange', () => {
                    if (worker.state === 'installed' && navigator.serviceWorker.controller) offerUpdate(worker);
                });
            });
            // التطبيق المثبّت قد يبقى مفتوحاً أياماً: يُفحص التحديث عند العودة إليه
            document.addEventListener('visibilitychange', () => {
                if (document.visibilityState === 'visible') reg.update().catch(() => { });
            });
        }).catch(err => console.warn('تعذّر تفعيل العمل دون اتصال:', err));
    }

    global.installPWA = installPWA;
    global.NoorPwa = { canInstall: () => !isInstalled() && (!!deferredPrompt || isIos()), isInstalled, install: installPWA };
})(window);
