// sw.js — Service Worker لمنصة نور
const CACHE_NAME = 'noor-v43'; // v43: ضبط واجهة الهاتف، التثبيت والتحديث من داخل المنصة، والعمل دون اتصال بالملفات نفسها التي تطلبها الصفحة؛ v42: المعاينة لا تلتقطها برامج التحميل (IDM)؛ v41: معاينة موحّدة للمطبوعات، اختيار الخط (Cairo/تجوال)، تنظيم نوافذ الإضافة والتعديل؛ v40: كشف الحضور الشهري PDF؛ v39: كل رسائل الخطأ بالعربية مع السبب؛ v38: إصلاح تكرار حقل التاريخ (Maximum call stack) وعرض رسالة بيانات الدخول، وإصلاح إضافة طالب بولي أمر موجود ورسالة HTTP 400؛ v37: زر العين لإظهار كلمة المرور في كل النماذج؛ v36: مراسلة المحفّظ والإدارة؛ v35: صفحة دخول جديدة (زخرفة وبطاقة ولوح تعريف)، نجوم الحلقات بعد الإحصاءات والرسوم في لوحة التحكم؛ v33: صفحة الحفظ — نظرة على تقدم الطلاب، جلسات مضغوطة، شريط الهدف الشهري؛ v32: بطاقة نجوم الحلقات بعرض كامل وقوائم مطوية؛ v31: المستوى يُحسب تلقائياً من الأجزاء المحفوظة؛ v30: تحميل أسرع — الملفات ذات الإصدار من الذاكرة، ومهلة قصيرة للشبكة البطيئة؛ v29: رسالة خطأ المكتبة الفعلية، تسهيل الاستخدام — نافذة تسميع مبسّطة، الحضور بنقرة، نجم الحلقة، بطاقة اليوم، رسائل الطالب وطلبات الإذن؛ v27: نص قالون دون إنترنت، اختيار الآيات بنصّها، عارض المصحف، العدّ المدني؛ v26: صفحة متابعة الأبناء، المحفوظ بالترتيب العكسي؛ v25: إزالة البريد، الدخول بالهاتف أو اسم المستخدم، نطاق المتصدرين؛ v24: صفحة الإعدادات بتبويبات، سلّم التقديرات، نقاط الحضور والتقديرات، عناصر التقييم الاختيارية؛ v23: قائمة الحساب، تاريخ جلسة التسميع، محادثات الرسائل، تنبيه صلاحية الإعدادات؛ v22: تحسينات الهاتف (mobile.css)؛ v21: أيقونة الآيفون وفتح التطبيق المثبّت على index.html؛ v20: الإشعارات، مراجعة اليوم، الخريطة الحرارية، التحليلات، التقرير الشهري
// الملفات الثابتة التي لا تُذكر في الصفحات؛ أما ملفات js و css فتُقرأ روابطها من الصفحتين نفسيهما
const PAGES = ['/index.html', '/landing.html', '/'];
const STATIC_ASSETS = ['/manifest.json', '/img/logo-mark.svg', '/icon-192.png', '/icon-512.png', '/apple-touch-icon.png', '/fonts/Cairo-arabic.woff2', '/fonts/Cairo-latin.woff2', '/fonts/UthmanicQaloun.woff2'];
const FONT_CACHE = 'noor-fonts-v1';
// صفحات المصحف ونص قالون: ذاكرة مستقلة لا تُمسح مع تحديثات المنصة (تعمل دون إنترنت بعد أول عرض)
const QURAN_CACHE = 'noor-quran-v1';
const FONT_ORIGINS = ['https://fonts.googleapis.com', 'https://fonts.gstatic.com'];
const CDN_HOSTS = ['cdnjs.cloudflare.com', 'cdn.jsdelivr.net'];
// أقصى انتظار للشبكة قبل عرض النسخة المحفوظة من الصفحة (شبكات الجوال البطيئة)
const PAGE_TIMEOUT_MS = 4000;
self.addEventListener('install', event => event.waitUntil(precache()));

/** يحفظ الصفحتين وكل ما تطلبانه من js و css برابطه الكامل (?v=) فتطابق الذاكرة طلبات الصفحة. */
async function precache() {
  const cache = await caches.open(CACHE_NAME);
  const urls = new Set(STATIC_ASSETS);
  for (const page of PAGES) {
    const response = await fetch(page, { cache: 'no-cache' });
    if (!response.ok) throw new Error(page + ' ' + response.status);
    await cache.put(page, response.clone());
    const html = await response.text();
    for (const [, url] of html.matchAll(/<(?:script|link)[^>]*?(?:src|href)="([^"]+\.(?:js|css)(?:\?[^"]*)?)"/g)) urls.add(url);
  }
  // ملف واحد متعثر لا يمنع بقية الملفات؛ يُحفظ لاحقاً عند أول طلب له
  await Promise.allSettled([...urls].map(async url => {
    const response = await fetch(url, { mode: 'cors' });
    if (response.ok) await cache.put(url, response);
  }));
}

// النسخة الجديدة تنتظر حتى يضغط المستخدم «تحديث الآن» أو يغلق المنصة
self.addEventListener('message', event => {
  if (event.data && event.data.type === 'SKIP_WAITING') self.skipWaiting();
});

self.addEventListener('activate', event => {
  event.waitUntil(
    caches.keys().then(keys =>
      Promise.all(
        keys
          .filter(k => k !== CACHE_NAME && k !== FONT_CACHE && k !== QURAN_CACHE)
          .map(k => caches.delete(k))
      )
    ).then(() => self.clients.claim())
  );
});

self.addEventListener('fetch', event => {
  const request = event.request;
  if (request.method !== 'GET') return; // الكتابة تذهب للخادم مباشرة دون تدخل
  const url = new URL(request.url);

  if (url.pathname.startsWith('/uploads/')) {
    event.respondWith(fetch(request));
    return;
  }

  if (url.pathname.startsWith('/api/')) {
    event.respondWith(
      fetch(request).catch(() =>
        new Response(JSON.stringify({ message: 'لا يوجد اتصال بالإنترنت' }),
          { status: 503, headers: { 'Content-Type': 'application/json; charset=utf-8' } })
      )
    );
    return;
  }

  if (FONT_ORIGINS.some(origin => url.href.startsWith(origin))) {
    event.respondWith(cacheFirst(request, FONT_CACHE));
    return;
  }

  // صفحات المصحف ونص قالون لا تتغير: من الذاكرة دائماً بعد أول تحميل
  if (url.pathname.startsWith('/mushaf/') || url.pathname.startsWith('/data/')) {
    event.respondWith(cacheFirst(request, QURAN_CACHE));
    return;
  }

  // المكتبات الخارجية بإصدار ثابت في الرابط
  if (CDN_HOSTS.includes(url.hostname)) {
    event.respondWith(cacheFirst(request, CACHE_NAME));
    return;
  }

  // الصفحة نفسها: الشبكة أولاً لتصل التحديثات، لكن لا ننتظر شبكة بطيئة أكثر من ثوانٍ قليلة
  if (request.mode === 'navigate' || url.pathname === '/' || url.pathname.endsWith('.html') ||
      url.pathname.endsWith('/sw.js') || url.pathname.endsWith('/manifest.json')) {
    event.respondWith(networkFirst(request, PAGE_TIMEOUT_MS, () => caches.match('/index.html')));
    return;
  }

  if (url.pathname.startsWith('/js/') || url.pathname.startsWith('/css/') || url.pathname.endsWith('.js') || url.pathname.endsWith('.css')) {
    // الملف ذو الإصدار (?v=) لا يتغير محتواه أبداً: من الذاكرة فوراً.
    // بدون إصدار: يُعرض المخزّن فوراً ويُحدَّث في الخلفية للمرة القادمة.
    event.respondWith(url.searchParams.has('v') ? cacheFirst(request, CACHE_NAME) : staleWhileRevalidate(request));
    return;
  }

  event.respondWith(cacheFirst(request, CACHE_NAME));
});

function cacheFirst(request, cacheName) {
  return caches.open(cacheName).then(cache =>
    cache.match(request).then(cached => cached || fetch(request).then(response => {
      if (response.ok && request.url.startsWith('http')) cache.put(request, response.clone());
      return response;
    }))
  );
}

function staleWhileRevalidate(request) {
  return caches.open(CACHE_NAME).then(cache =>
    cache.match(request).then(cached => {
      const refresh = fetch(request).then(response => {
        if (response.ok) cache.put(request, response.clone());
        return response;
      }).catch(() => cached);
      return cached || refresh;
    })
  );
}

function networkFirst(request, timeoutMs, fallback) {
  return new Promise(resolve => {
    let settled = false;
    const useCache = () => caches.match(request).then(r => r || fallback());
    const timer = setTimeout(() => {
      useCache().then(cached => { if (cached && !settled) { settled = true; resolve(cached); } });
    }, timeoutMs);
    fetch(request)
      .then(response => {
        if (response.ok) {
          const copy = response.clone(); // يُنسخ فوراً قبل أن تقرأ الصفحة جسم الاستجابة
          caches.open(CACHE_NAME).then(cache => cache.put(request, copy));
        }
        if (!settled) { settled = true; clearTimeout(timer); resolve(response); }
      })
      .catch(() => {
        clearTimeout(timer);
        if (!settled) useCache().then(r => { settled = true; resolve(r || Response.error()); });
      });
  });
}
