// reports.js - تقارير الطالب وشهاداته ومنح الوسام
(function(global) {
    'use strict';

    function showLoading(text) {
        const el = document.getElementById('globalLoading');
        const label = document.getElementById('loadingText');
        if (label) label.textContent = text || 'جاري التحميل...';
        if (el) el.classList.add('show');
    }
    
    function hideLoading() {
        const el = document.getElementById('globalLoading');
        if (el) el.classList.remove('show');
    }

    // المستندات تُعرض في نافذة المعاينة الموحّدة (print-preview.js)
    const exportStudentPDF = studentId => global.NoorPrint.studentReport(studentId);
    const exportCertificatePDF = studentId => global.NoorPrint.certificate(studentId);

    async function grantBadge(studentId) {
        showLoading('جاري منح الوسام...');
        try {
            const res = await fetch(`${API_URL}/reports/certificate/${studentId}/grant-badge`, {
                method: 'POST',
                headers: { 'Authorization': `Bearer ${TOKEN}` }
            });
            if (res.status === 401) {
                if (typeof logout === 'function') logout();
                throw new Error('انتهت الجلسة، يرجى تسجيل الدخول مجدداً');
            }
            if (!res.ok) {
                const err = await res.json().catch(() => ({}));
                throw new Error(err.message || 'تعذر منح الوسام');
            }
            showToast('تم منح وسام التميز بنجاح', 'success');
        } catch (err) {
            showToast(err.message || 'فشل منح الوسام', 'error');
        } finally {
            hideLoading();
        }
    }

    global.exportStudentPDF = exportStudentPDF;
    global.exportCertificatePDF = exportCertificatePDF;
    global.grantBadge = grantBadge;
    global.showLoading = showLoading;
    global.hideLoading = hideLoading;
})(window);
