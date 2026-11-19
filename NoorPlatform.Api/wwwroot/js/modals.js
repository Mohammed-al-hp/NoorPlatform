/**
 * منصة نور — التنقل بين الصفحات (shell)
 */
(function (global) {
    'use strict';

    const PAGE_TITLES = {
        dashboard: ['الرئيسية', 'نظرة عامة على المركز'],
        // المحفّظ يرى عنواناً خاصاً بحلقته (انظر titleFor)
        messages: ['الرسائل', 'تواصل مباشر وطلبات الإذن'],
        students: ['إدارة الطلاب', 'الطلاب المسجلون'],
        teachers: ['إدارة المحفظين', 'فريق التحفيظ'],
        circles: ['الحلقات الدراسية', 'جداول الحلقات'],
        attendance: ['الحضور', 'الكل حاضر بنقرة، ثم عدّل الغائبين فقط'],
        memorization: ['التسميع', 'سجّل جلسة أو تابع تقدّم الطالب'],
        announcements: ['الإعلانات', 'آخر الأخبار'],
        studentView: ['يومي', 'تقدّمك وترتيبك هذا الأسبوع'],
        parentView: ['أبنائي', 'ما حدث اليوم وتقدّم كل ابن'],
        payments: ['إدارة المدفوعات', 'الفواتير والرسوم'],
        parentFees: ['الرسوم', 'فواتير الأبناء'],
        library: ['المكتبة', 'المتون والكتب النافعة'],
        parents: ['إدارة أولياء الأمور', 'ربط الأبناء بالحسابات'],
        users: ['إدارة المستخدمين', 'جميع حسابات المنصة'],
        reports: ['التقارير', 'تقارير الأداء والحضور والحفظ'],
        analytics: ['التحليلات والتوقعات', 'الإنذار المبكر ومقارنة الأداء'],
        settings: ['الإعدادات', 'إعدادات المنصة والنظام'],
        expenses: ['إدارة المصروفات', 'تسجيل المصروفات والعهد المالية'],
        evaluation: ['التقييم التربوي', 'متون · أهداف · فترات · لباس · صلاة'],
        myPrayer: ['صلاتي', 'سجّل صلاتك في المسجد'],
        myEvaluations: ['تقييمات الفترة', 'التقييم العام المحفوظ من الشيخ'],
        parentHome: ['متابعة البيت', 'تقييم أسبوعي لممارسة الابن في المنزل'],
    };

    // مصدر موحّد — يستخدمه أيضاً auth.js عبر global.NoorStaffOnlyPages
    const STAFF_ONLY_PAGES = ['analytics', 'attendance', 'memorization', 'evaluation', 'students', 'teachers', 'circles', 'payments', 'reports', 'settings', 'users', 'parents', 'expenses'];    global.NoorStaffOnlyPages = STAFF_ONLY_PAGES;

    function navigate(page, el) {
        const role = global.NoorApp?.state?.user?.role;
        const isStaff = role === 'Admin' || role === 'Teacher';
        // منع فتح صفحات الإدارة للطالب/ولي الأمر — يمنع استدعاءات API التلقائية و403
        if (!isStaff && (STAFF_ONLY_PAGES.includes(page) || page === 'dashboard')) {
            page = role === 'Parent' ? 'parentView' : 'studentView';
            el = document.querySelector(role === 'Parent'
                ? '#parentSection .nav-item'
                : '#studentSection .nav-item');
        }

        // ─── إصلاح: صفحات حصرية للأدمن فقط دون المحفّظ ───
        const ADMIN_ONLY_PAGES = ['analytics', 'users', 'parents', 'teachers', 'circles', 'payments', 'reports', 'settings', 'expenses'];
        if (role === 'Teacher' && ADMIN_ONLY_PAGES.includes(page)) {
            page = 'dashboard';
            el = document.querySelector('.nav-item');
            if (typeof global.showToast === 'function') global.showToast('غير مصرح لك بالوصول لهذه الصفحة', 'error');
        }

        document.querySelectorAll('.content').forEach(c => c.classList.remove('active'));
        document.querySelectorAll('.nav-item').forEach(n => n.classList.remove('active'));
        const target = document.getElementById('page-' + page);
        if (target) target.classList.add('active');
        if (el) el.classList.add('active');

        const titles = (role === 'Teacher' && page === 'dashboard')
            ? ['الرئيسية', 'حلقتي اليوم']
            : PAGE_TITLES[page];
        if (titles) {
            const pt = document.getElementById('pageTitle');
            const ps = document.getElementById('pageSubtitle');
            if (pt) pt.textContent = titles[0];
            if (ps) ps.textContent = titles[1];
        }

        if (typeof global.NoorMarkActiveFab === 'function') global.NoorMarkActiveFab(page);
        if (typeof global._onNavigatePage === 'function') global._onNavigatePage(page);
        if (history.pushState) history.pushState({ page }, '', '#' + page);
        global.NoorApp?.ui?.closeSidebar();
    }

    function navBottom(page, el) {
        document.querySelectorAll('.bottom-nav-item').forEach(i => i.classList.remove('active'));
        if (el) el.classList.add('active');
        const navEl = document.querySelector('[onclick*="navigate(\'' + page + '\'"]');
        navigate(page, navEl);
    }

    global.NoorApp = global.NoorApp || {};
    global.NoorApp.navigate = navigate;
    global.navigate = navigate;
    global.navBottom = navBottom;
})(window);
