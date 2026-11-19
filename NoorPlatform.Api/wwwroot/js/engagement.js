/**
 * منصة نور — التحفيز: نجم الحلقة الأسبوعي، ترتيب الطالب في حلقته، وبطاقة «اليوم».
 * المحفّظ/الإدارة: بطاقة لكل حلقة (متصدر هذا الأسبوع + نجم الأسبوع الماضي وتسجيل مكافأته).
 * الطالب: ماذا حدث اليوم، كم نقطة، ما الدرس القادم، وترتيبه هذا الأسبوع.
 * ولي الأمر: بطاقة «اليوم» لكل ابن.
 */
(function (global) {
    'use strict';

    const app = () => global.NoorApp;
    const apiFetch = (e, m, b) => app().api.apiFetch(e, m, b);
    const esc = (s) => (global.escapeHtml ? global.escapeHtml(s) : String(s ?? ''));
    const ic = (n, s) => (global.Icon ? global.Icon(n, { size: s || 14 }) : '');

    const ATTENDANCE_LOOK = {
        Present: { cls: 'is-present', icon: 'check-circle' },
        Late: { cls: 'is-late', icon: 'clock' },
        ExcusedAbsence: { cls: 'is-excused', icon: 'file-text' },
        UnexcusedAbsence: { cls: 'is-absent', icon: 'x-circle' }
    };

    const role = () => app()?.state?.user?.role;
    const firstName = (name) => String(name || '').trim().split(/\s+/)[0] || '';
    const initial = (name) => esc(String(name || '').trim().charAt(0));
    const medal = (rank) => rank === 1 ? '🥇' : rank === 2 ? '🥈' : rank === 3 ? '🥉' : `<span class="rank-num">${rank}</span>`;

    // ═══════════════════════ المحفّظ والإدارة ═══════════════════════

    let pendingAward = null;
    /** من يمكن تكريمه في البطاقات المعروضة: المفتاح «حلقة:طالب». */
    const awardTargets = new Map();

    async function loadStaffStars() {
        const panel = document.getElementById('weeklyStarsPanel');
        if (!panel) return;
        if (role() !== 'Teacher' && role() !== 'Admin') { panel.hidden = true; return; }
        try {
            const circles = await apiFetch('/weekly-stars');
            if (!circles?.length) { panel.hidden = true; return; }
            awardTargets.clear();
            panel.hidden = false;
            panel.innerHTML = `
                <div class="star-panel-head">
                    <h3>${ic('award', 18)} نجوم الحلقات</h3>
                    <span>${esc(circles[0].currentWeek.weekLabel)}</span>
                </div>
                <div class="star-cards">${circles.map(renderCircleCard).join('')}</div>`;
        } catch (e) {
            panel.hidden = true;
        }
    }

    function renderCircleCard(c) {
        const cur = c.currentWeek;
        const prev = c.previousWeek;
        const leaders = (cur.ranking || []).filter(r => r.points > 0);
        const prevStar = (prev.stars || [])[0];
        const awarded = prev.award;

        const leaderList = leaders.length
            ? `<ol class="star-ranking">${leaders.map(r => `
                    <li>
                        <span class="star-rank">${medal(r.rank)}</span>
                        <span class="star-name">${esc(r.fullName)}</span>
                        <span class="star-points">${r.points} <small>نقطة</small></span>
                    </li>`).join('')}</ol>`
            : `<p class="star-empty">لم تُسجَّل نقاط هذا الأسبوع بعد — أول تسميع يصنع المتصدر!</p>`;

        let previousBlock;
        if (!prevStar) {
            previousBlock = `<p class="star-prev-empty">لا يوجد نجم للأسبوع الماضي</p>`;
        } else if (awarded) {
            const awardedName = (prev.stars || []).find(s => s.studentId === awarded.studentId)?.fullName || prevStar.fullName;
            previousBlock = `
                <div class="star-prev is-awarded">
                    <span class="star-prev-badge">★</span>
                    <div><strong>${esc(awardedName)}</strong><span>كُرّم بـ: ${esc(awarded.reward)}</span></div>
                    <span class="star-prev-done">${ic('check-circle', 14)} سُلّمت</span>
                </div>`;
        } else {
            const tie = (prev.stars || []).length > 1;
            previousBlock = (prev.stars || []).map(s => {
                const key = `${Number(c.circleId)}:${Number(s.studentId)}`;
                awardTargets.set(key, {
                    circleId: Number(c.circleId),
                    studentId: Number(s.studentId),
                    weekStart: prev.weekStart,
                    fullName: s.fullName,
                    meta: `${c.circleName} — ${s.points} نقطة (${prev.weekLabel})`
                });
                return `
                <div class="star-prev">
                    <span class="star-prev-badge">★</span>
                    <div><strong>${esc(s.fullName)}</strong><span>${s.points} نقطة${tie ? ' — تعادل' : ''}</span></div>
                    <button type="button" class="btn btn-gold btn-sm" onclick="NoorEngagement.openAward('${key}')">${ic('award', 13)} تكريم</button>
                </div>`;
            }).join('');
        }

        return `
            <article class="star-card">
                <header>
                    <strong>${esc(c.circleName)}</strong>
                    <span>${c.studentCount} طالب</span>
                </header>
                <div class="star-card-section">
                    <h4>متصدرو هذا الأسبوع</h4>
                    ${leaderList}
                </div>
                <div class="star-card-section star-card-prev">
                    <h4>نجم الأسبوع الماضي <small>${esc(prev.weekLabel)}</small></h4>
                    ${previousBlock}
                </div>
            </article>`;
    }

    function openAward(key) {
        const target = awardTargets.get(key);
        if (!target) return;
        pendingAward = { circleId: target.circleId, studentId: target.studentId, weekStart: target.weekStart };
        const nameEl = document.getElementById('awardStudentName');
        const metaEl = document.getElementById('awardStudentMeta');
        if (nameEl) nameEl.textContent = target.fullName;
        if (metaEl) metaEl.textContent = target.meta;
        const input = document.getElementById('awardReward');
        if (input) input.value = '';
        document.querySelectorAll('#awardQuick button').forEach(b => b.classList.remove('active'));
        app().ui.openModal('weeklyStarAwardModal');
    }

    async function saveAward() {
        if (!pendingAward) return;
        const reward = document.getElementById('awardReward')?.value?.trim();
        if (!reward) {
            app().ui.showToast('اختر المكافأة أو اكتبها', 'error');
            return;
        }
        const btn = document.getElementById('btnSaveAward');
        try {
            if (global.setBtnLoading) global.setBtnLoading(btn, true);
            const res = await apiFetch('/weekly-stars/award', 'POST', { ...pendingAward, reward });
            app().ui.closeModal('weeklyStarAwardModal');
            app().ui.showToast(res?.message || 'تم تسجيل التكريم', 'success');
            pendingAward = null;
            loadStaffStars();
        } catch (e) {
            app().api.handleApiError(e);
        } finally {
            if (global.setBtnLoading) global.setBtnLoading(btn, false);
        }
    }

    document.getElementById('awardQuick')?.addEventListener('click', e => {
        const b = e.target.closest('button');
        if (!b) return;
        document.querySelectorAll('#awardQuick button').forEach(x => x.classList.toggle('active', x === b));
        const input = document.getElementById('awardReward');
        if (input) input.value = b.textContent.trim();
    });

    // ═══════════════════════ بطاقة «اليوم» ═══════════════════════

    function renderToday(t, { compact } = {}) {
        const att = t.attendance ? ATTENDANCE_LOOK[t.attendance.status] : null;
        const sessions = t.sessions || [];
        const sessionsHtml = sessions.length
            ? `<ul class="today-sessions">${sessions.map(s => `
                    <li class="${s.passed ? 'is-passed' : 'is-retry'}">
                        <span class="today-session-kind">${esc(s.kind)}</span>
                        <span class="today-session-title">${esc(s.title)}</span>
                        <span class="today-session-grade">${esc(s.evaluation || '')}</span>
                        <span class="today-session-points">${s.points > 0 ? '+' + s.points : '—'}</span>
                    </li>`).join('')}</ul>`
            : '';
        const week = t.week;

        return `
            <article class="today-card${compact ? ' is-compact' : ''}">
                <header class="today-head">
                    <div class="today-avatar">${initial(t.fullName)}</div>
                    <div class="today-who">
                        <strong>${compact ? esc(t.fullName) : 'يومك'}</strong>
                        <span>${esc(t.dateLabel)}${t.circleName ? ' • ' + esc(t.circleName) : ''}</span>
                    </div>
                    ${att ? `<span class="today-att ${att.cls}">${ic(att.icon, 14)} ${esc(t.attendance.label)}</span>`
                          : `<span class="today-att is-none">لم يُسجَّل الحضور</span>`}
                </header>
                <p class="today-message">${esc(t.message)}</p>
                ${sessionsHtml}
                <div class="today-stats">
                    <div class="today-stat is-points">
                        <span class="today-stat-value">${t.pointsToday > 0 ? '+' + t.pointsToday : '0'}</span>
                        <span class="today-stat-label">نقاط اليوم</span>
                    </div>
                    <div class="today-stat">
                        <span class="today-stat-value">${week ? (week.isLeader ? '★ 1' : week.rank) : '—'}</span>
                        <span class="today-stat-label">${week ? `الترتيب من ${week.studentCount}` : 'الترتيب'}</span>
                    </div>
                    <div class="today-stat">
                        <span class="today-stat-value">${t.totalPoints}</span>
                        <span class="today-stat-label">مجموع النقاط</span>
                    </div>
                </div>
                ${t.nextLesson ? `
                <div class="today-next">
                    ${ic('book-open', 16)}
                    <span>الدرس القادم: <strong>${esc(t.nextLesson.text)}</strong></span>
                </div>` : ''}
            </article>`;
    }

    function renderWeek(w, mine) {
        if (!w?.hasCircle) return '';
        const top = w.top || [];
        const prevStars = w.previousWeek?.stars || [];
        const amStar = prevStars.some(s => s.isMe);
        const motivate = w.isLeader
            ? 'أنت متصدر الحلقة هذا الأسبوع! حافظ على مكانك 🌟'
            : w.pointsToNext > 0
                ? `${w.pointsToNext} نقطة فقط وتتقدّم للمركز ${w.rank - 1}`
                : 'سمّع اليوم لتدخل قائمة المتصدرين';

        return `
            <article class="week-card">
                <header>
                    <h3>${ic('award', 18)} ${mine ? 'ترتيبي هذا الأسبوع' : 'ترتيب الحلقة هذا الأسبوع'}</h3>
                    <span>${esc(w.weekLabel)}</span>
                </header>
                ${w.rank ? `
                <div class="week-me${w.isLeader ? ' is-leader' : ''}">
                    <div class="week-me-rank">${w.isLeader ? '★' : w.rank}</div>
                    <div>
                        <strong>${w.isLeader ? 'المركز الأول' : 'المركز ' + w.rank} من ${w.studentCount}</strong>
                        <span>${w.points} نقطة هذا الأسبوع</span>
                    </div>
                </div>
                <p class="week-motivate">${esc(motivate)}</p>` : ''}
                ${top.length ? `<ol class="star-ranking">${top.map(r => `
                    <li class="${r.isMe ? 'is-me' : ''}">
                        <span class="star-rank">${medal(r.rank)}</span>
                        <span class="star-name">${esc(r.isMe ? r.fullName + ' (أنا)' : r.fullName)}</span>
                        <span class="star-points">${r.points}</span>
                    </li>`).join('')}</ol>` : ''}
                ${prevStars.length ? `
                <div class="week-prev${amStar ? ' is-me' : ''}">
                    <span class="star-prev-badge">★</span>
                    <span>${amStar ? 'كنتَ نجم الحلقة الأسبوع الماضي، ما شاء الله!' : 'نجم الأسبوع الماضي: ' + esc(prevStars.map(s => firstName(s.fullName)).join(' و'))}
                    ${w.previousWeek.reward ? ` — كُرّم بـ${esc(w.previousWeek.reward)}` : ''}</span>
                </div>` : ''}
                ${w.starCount > 0 ? `<p class="week-stars-count">${'★'.repeat(Math.min(w.starCount, 10))} <span>${mine ? 'كنتَ' : 'كان'} نجم الحلقة ${w.starCount} ${w.starCount === 1 ? 'مرة' : 'مرات'}</span></p>` : ''}
            </article>`;
    }

    async function loadStudentToday() {
        const todayEl = document.getElementById('studentTodayCard');
        const weekEl = document.getElementById('studentWeekCard');
        if (!todayEl || role() !== 'Student') return;
        todayEl.innerHTML = '<div class="today-card is-loading"></div>';
        const [today, week] = await Promise.all([
            apiFetch('/today/my').catch(() => null),
            apiFetch('/weekly-stars/my').catch(() => null)
        ]);
        todayEl.innerHTML = today ? renderToday(today) : '';
        if (weekEl) weekEl.innerHTML = week ? renderWeek(week, true) : '';
    }

    async function renderParentToday(children) {
        const wrap = document.getElementById('parentTodayCards');
        if (!wrap || !Array.isArray(children) || !children.length) { if (wrap) wrap.innerHTML = ''; return; }
        const results = await Promise.all(children.map(c =>
            apiFetch(`/today/${Number(c.id)}`).catch(() => null)));
        wrap.innerHTML = results.filter(Boolean).map(t => renderToday(t, { compact: true })).join('');
    }

    global.NoorEngagement = { loadStaffStars, openAward, saveAward, loadStudentToday, renderParentToday, renderWeek };
})(window);
