import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import '../../../config/theme.dart';
import '../../../core/utils/formatters.dart';
import '../../../data/models/message_models.dart';
import '../../../di/injection_container.dart';
import '../../blocs/portal/portal_cubits.dart';
import '../../widgets/async_body.dart';
import '../../widgets/engagement_widgets.dart';

/// رسائل الأسرة: ولي الأمر أو الطالب يراسل المحفّظ أو الإدارة، ويطلب إذناً بالغياب ليوم محدد.
class ParentMessagesScreen extends StatelessWidget {
  /// للطالب: تُفتح من «المزيد» فتظهر بشريط رجوع وعبارات بصيغته.
  final bool isStudent;
  const ParentMessagesScreen({super.key, this.isStudent = false});

  @override
  Widget build(BuildContext context) {
    return BlocProvider(
      create: (_) => MessagesCubit(sl())..load(),
      child: _MessagesView(isStudent: isStudent),
    );
  }
}

class _MessagesView extends StatelessWidget {
  final bool isStudent;
  const _MessagesView({required this.isStudent});

  Future<void> _compose(BuildContext context, {bool leave = false}) async {
    final cubit = context.read<MessagesCubit>();
    await showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      builder: (_) => BlocProvider.value(
        value: cubit,
        child: _ComposeSheet(startAsLeave: leave),
      ),
    );
  }

  Future<void> _reply(BuildContext context, SentMessageModel thread) async {
    final cubit = context.read<MessagesCubit>();
    final ctrl = TextEditingController();
    await showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      builder: (ctx) => Padding(
        padding: EdgeInsets.only(
          left: 16,
          right: 16,
          top: 16,
          bottom: MediaQuery.of(ctx).viewInsets.bottom + 16,
        ),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Text('رد إلى: ${thread.recipientName}', style: Theme.of(ctx).textTheme.titleMedium),
            const SizedBox(height: 12),
            TextField(
              controller: ctrl,
              autofocus: true,
              maxLines: 4,
              maxLength: 2000,
              decoration: const InputDecoration(labelText: 'نص الرد'),
            ),
            const SizedBox(height: 8),
            BlocBuilder<MessagesCubit, MessagesState>(
              bloc: cubit,
              builder: (ctx2, st) => ElevatedButton.icon(
                onPressed: st.submitting
                    ? null
                    : () async {
                        final text = ctrl.text.trim();
                        if (text.isEmpty) return;
                        final ok = await cubit.reply(thread.id, text);
                        if (ok && ctx.mounted) Navigator.pop(ctx);
                      },
                icon: const Icon(Icons.send_rounded),
                label: const Text('إرسال الرد'),
              ),
            ),
          ],
        ),
      ),
    );
    ctrl.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('الرسائل')),
      floatingActionButton: BlocBuilder<MessagesCubit, MessagesState>(
        builder: (context, state) => Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.end,
          children: [
            FloatingActionButton.extended(
              heroTag: 'leave',
              backgroundColor: NoorTheme.accentGold,
              foregroundColor: Colors.white,
              onPressed: state.submitting ? null : () => _compose(context, leave: true),
              icon: const Icon(Icons.event_busy_rounded),
              label: const Text('طلب إذن'),
            ),
            const SizedBox(height: 10),
            FloatingActionButton.extended(
              heroTag: 'message',
              onPressed: state.submitting ? null : () => _compose(context),
              icon: const Icon(Icons.edit_rounded),
              label: const Text('رسالة'),
            ),
          ],
        ),
      ),
      body: BlocConsumer<MessagesCubit, MessagesState>(
        listener: (context, state) {
          if (state.successMessage != null) {
            ScaffoldMessenger.of(context).showSnackBar(
              SnackBar(content: Text(state.successMessage!)),
            );
          }
          if (state.error != null && state.status != PortalLoadStatus.error) {
            ScaffoldMessenger.of(context).showSnackBar(
              SnackBar(content: Text(state.error!), backgroundColor: NoorTheme.error),
            );
          }
        },
        builder: (context, state) {
          return AsyncBody(
            pullToRefresh: false,
            isLoading: state.status == PortalLoadStatus.loading || state.status == PortalLoadStatus.initial,
            isEmpty: state.status == PortalLoadStatus.loaded && state.messages.isEmpty,
            emptyTitle: 'لا توجد رسائل بعد',
            emptySubtitle: 'تحتاج إذناً لغياب أو لديك سؤال؟ اضغط «طلب إذن» أو «رسالة».',
            errorMessage: state.status == PortalLoadStatus.error ? state.error : null,
            onRetry: () => context.read<MessagesCubit>().load(),
            child: RefreshIndicator(
              onRefresh: () => context.read<MessagesCubit>().load(),
              child: ListView.builder(
                physics: const AlwaysScrollableScrollPhysics(),
                // مساحة أسفل القائمة حتى لا يغطي الزران آخر رسالة
                padding: const EdgeInsets.fromLTRB(NoorTheme.spacingMd, NoorTheme.spacingMd, NoorTheme.spacingMd, 150),
                itemCount: state.messages.length,
                itemBuilder: (context, i) {
                  final m = state.messages[i];
                  return SectionCard(
                    title: '${m.isIncoming ? 'من' : 'إلى'}: ${m.recipientName}',
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        if (m.leave != null) LeaveBanner(leave: m.leave!),
                        Text(m.content),
                        const SizedBox(height: 8),
                        Row(
                          children: [
                            Text(Formatters.displayDateTime(m.createdAt), style: Theme.of(context).textTheme.bodySmall),
                            const Spacer(),
                            if (m.hasUnread)
                              const Icon(Icons.mark_email_unread_rounded, size: 18, color: NoorTheme.primaryGreen),
                          ],
                        ),
                        for (final r in m.replies) _ReplyBubble(reply: r),
                        Align(
                          alignment: AlignmentDirectional.centerEnd,
                          child: TextButton.icon(
                            onPressed: state.submitting ? null : () => _reply(context, m),
                            icon: const Icon(Icons.reply_rounded, size: 18),
                            label: const Text('رد'),
                          ),
                        ),
                      ],
                    ),
                  );
                },
              ),
            ),
          );
        },
      ),
    );
  }
}

/// نافذة رسالة جديدة أو طلب إذن.
class _ComposeSheet extends StatefulWidget {
  final bool startAsLeave;
  const _ComposeSheet({required this.startAsLeave});

  @override
  State<_ComposeSheet> createState() => _ComposeSheetState();
}

class _ComposeSheetState extends State<_ComposeSheet> {
  late bool _leave = widget.startAsLeave;
  /// «Admin» أو رقم المحفّظ نصاً.
  String? _recipient;
  int? _studentId;
  late DateTime _leaveDate = _libyaToday().add(const Duration(days: 1));
  final _content = TextEditingController();

  static DateTime _libyaToday() {
    final now = DateTime.now().toUtc().add(const Duration(hours: 2));
    return DateTime(now.year, now.month, now.day);
  }

  static String _ymd(DateTime d) =>
      '${d.year.toString().padLeft(4, '0')}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';

  @override
  void initState() {
    super.initState();
    final options = context.read<MessagesCubit>().state.options;
    // المحفّظ أولاً: هو من يقرر الإذن عادة
    _recipient = options.teachers.isNotEmpty ? '${options.teachers.first.id}' : 'Admin';
    if (options.students.length == 1) _studentId = options.students.first.id;
  }

  @override
  void dispose() {
    _content.dispose();
    super.dispose();
  }

  Future<void> _pickDate() async {
    final today = _libyaToday();
    final picked = await showDatePicker(
      context: context,
      initialDate: _leaveDate,
      firstDate: today.subtract(const Duration(days: 7)),
      lastDate: today.add(const Duration(days: 60)),
      helpText: 'يوم الإذن',
    );
    if (picked != null) setState(() => _leaveDate = picked);
  }

  Future<void> _submit() async {
    final messenger = ScaffoldMessenger.of(context);
    final text = _content.text.trim();
    final options = context.read<MessagesCubit>().state.options;
    if (text.isEmpty) {
      messenger.showSnackBar(SnackBar(content: Text(_leave ? 'اكتب سبب الإذن' : 'يرجى كتابة نص الرسالة')));
      return;
    }
    if (_leave && options.students.length > 1 && _studentId == null) {
      messenger.showSnackBar(const SnackBar(content: Text('اختر الابن الذي تطلب له الإذن')));
      return;
    }
    final isAdmin = _recipient == null || _recipient == 'Admin';
    final ok = await context.read<MessagesCubit>().send(SendMessageRequest(
          recipientType: isAdmin ? 'Admin' : 'Teacher',
          recipientTeacherId: isAdmin ? null : int.tryParse(_recipient!),
          content: text,
          leaveDate: _leave ? _ymd(_leaveDate) : null,
          studentId: _leave ? _studentId : null,
        ));
    if (ok && mounted) Navigator.pop(context);
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final state = context.watch<MessagesCubit>().state;
    final options = state.options;
    final today = _libyaToday();
    final tomorrow = today.add(const Duration(days: 1));

    return Padding(
      padding: EdgeInsets.only(left: 16, right: 16, top: 16, bottom: MediaQuery.of(context).viewInsets.bottom + 16),
      child: SingleChildScrollView(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            SegmentedButton<bool>(
              segments: const [
                ButtonSegment(value: false, icon: Icon(Icons.chat_bubble_outline_rounded), label: Text('رسالة')),
                ButtonSegment(value: true, icon: Icon(Icons.event_busy_rounded), label: Text('طلب إذن')),
              ],
              selected: {_leave},
              onSelectionChanged: state.submitting ? null : (s) => setState(() => _leave = s.first),
            ),
            const SizedBox(height: 14),
            DropdownButtonFormField<String>(
              initialValue: _recipient,
              decoration: const InputDecoration(labelText: 'إلى'),
              items: [
                for (final t in options.teachers)
                  DropdownMenuItem(value: '${t.id}', child: Text('المحفّظ: ${t.fullName}')),
                const DropdownMenuItem(value: 'Admin', child: Text('إدارة المركز')),
              ],
              onChanged: state.submitting ? null : (v) => setState(() => _recipient = v),
            ),
            if (_leave) ...[
              if (options.students.length > 1) ...[
                const SizedBox(height: 10),
                DropdownButtonFormField<int>(
                  initialValue: _studentId,
                  decoration: const InputDecoration(labelText: 'الابن'),
                  items: [
                    for (final s in options.students) DropdownMenuItem(value: s.id, child: Text(s.fullName)),
                  ],
                  onChanged: state.submitting ? null : (v) => setState(() => _studentId = v),
                ),
              ],
              const SizedBox(height: 12),
              Text('يوم الإذن', style: theme.textTheme.titleSmall),
              const SizedBox(height: 6),
              Wrap(
                spacing: 8,
                runSpacing: 8,
                children: [
                  ChoiceChip(
                    label: const Text('اليوم'),
                    selected: _leaveDate == today,
                    onSelected: (_) => setState(() => _leaveDate = today),
                  ),
                  ChoiceChip(
                    label: const Text('غداً'),
                    selected: _leaveDate == tomorrow,
                    onSelected: (_) => setState(() => _leaveDate = tomorrow),
                  ),
                  ActionChip(
                    avatar: const Icon(Icons.calendar_month_rounded, size: 18),
                    label: Text(_leaveDate == today || _leaveDate == tomorrow
                        ? 'يوم آخر'
                        : LeaveBanner.dayLabel(_ymd(_leaveDate))),
                    onPressed: _pickDate,
                  ),
                ],
              ),
            ],
            const SizedBox(height: 12),
            TextField(
              controller: _content,
              enabled: !state.submitting,
              maxLines: 4,
              maxLength: 2000,
              decoration: InputDecoration(
                labelText: _leave ? 'سبب الإذن' : 'نص الرسالة',
                hintText: _leave ? 'مثال: موعد عند الطبيب، سفر عائلي...' : null,
              ),
            ),
            const SizedBox(height: 8),
            FilledButton.icon(
              onPressed: state.submitting ? null : _submit,
              icon: state.submitting
                  ? const SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                  : const Icon(Icons.send_rounded),
              label: Text(_leave ? 'إرسال الطلب' : 'إرسال'),
            ),
          ],
        ),
      ),
    );
  }
}

/// فقاعة رد داخل المحادثة: ردود الأسرة نفسها بلون مختلف عن ردود المحفّظ/الإدارة.
class _ReplyBubble extends StatelessWidget {
  final MessageReplyModel reply;
  const _ReplyBubble({required this.reply});

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Container(
      width: double.infinity,
      margin: const EdgeInsetsDirectional.only(top: 10, start: 16),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: reply.isMine
            ? NoorTheme.accentGold.withValues(alpha: 0.08)
            : NoorTheme.primaryGreen.withValues(alpha: 0.07),
        borderRadius: BorderRadius.circular(NoorTheme.radiusMd),
        // حدّ موحّد اللون: Flutter لا يسمح بـ borderRadius مع حدود غير موحّدة
        border: Border.all(color: NoorTheme.accentGold.withValues(alpha: 0.45)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              const Icon(Icons.reply_rounded, size: 16, color: NoorTheme.primaryGreen),
              const SizedBox(width: 4),
              Expanded(
                child: Text(reply.isMine ? 'ردك' : 'رد: ${reply.senderName}',
                    style: theme.textTheme.labelLarge?.copyWith(color: NoorTheme.primaryGreen)),
              ),
              Text(Formatters.displayDateTime(reply.createdAt), style: theme.textTheme.bodySmall),
            ],
          ),
          const SizedBox(height: 6),
          Text(reply.content),
        ],
      ),
    );
  }
}
