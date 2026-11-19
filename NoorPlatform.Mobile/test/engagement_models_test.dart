import 'package:flutter_test/flutter_test.dart';
import 'package:noor_mobile/data/models/engagement_models.dart';
import 'package:noor_mobile/data/models/message_models.dart';
import 'package:noor_mobile/presentation/widgets/engagement_widgets.dart';

void main() {
  group('LeaveInfo', () {
    test('general message has no leave info', () {
      expect(LeaveInfo.fromJson({'kind': 'General'}), isNull);
    });

    test('leave request parses date and status', () {
      final leave = LeaveInfo.fromJson({
        'kind': 'LeaveRequest',
        'leaveDate': '2026-11-20T00:00:00',
        'leaveStatus': 'Approved',
        'studentName': 'أحمد',
      })!;
      expect(leave.leaveDate, '2026-11-20');
      expect(leave.status, LeaveStatus.approved);
      expect(leave.studentName, 'أحمد');
    });
  });

  test('SendMessageRequest adds leave fields only for leave requests', () {
    const general = SendMessageRequest(recipientType: 'Admin', content: 'سؤال');
    expect(general.toJson().containsKey('kind'), isFalse);

    const leave = SendMessageRequest(
      recipientType: 'Teacher',
      recipientTeacherId: 3,
      content: 'موعد طبيب',
      leaveDate: '2026-11-20',
      studentId: 7,
    );
    expect(leave.toJson(), containsPair('kind', 'LeaveRequest'));
    expect(leave.toJson(), containsPair('leaveDate', '2026-11-20'));
    expect(leave.toJson(), containsPair('studentId', 7));
  });

  test('WeeklyStandingModel reads rank, top list and previous star', () {
    final w = WeeklyStandingModel.fromJson({
      'hasCircle': true,
      'circleName': 'حلقة الفجر',
      'weekLabel': 'من السبت 14/11 إلى الجمعة 20/11',
      'rank': 2,
      'studentCount': 12,
      'points': 60,
      'pointsToNext': 11,
      'isLeader': false,
      'top': [
        {'rank': 1, 'studentId': 1, 'fullName': 'بلال', 'points': 70, 'isMe': false},
        {'rank': 2, 'studentId': 2, 'fullName': 'أحمد', 'points': 60, 'isMe': true},
      ],
      'previousWeek': {
        'stars': [
          {'studentId': 2, 'fullName': 'أحمد', 'points': 90, 'isMe': true}
        ],
        'reward': 'مصحف',
      },
      'starCount': 3,
    });
    expect(w.rank, 2);
    expect(w.top.last.isMe, isTrue);
    expect(w.wasPreviousStar, isTrue);
    expect(w.previousReward, 'مصحف');
    expect(w.starCount, 3);
  });

  test('student without a circle has no standing', () {
    expect(WeeklyStandingModel.fromJson({'hasCircle': false}).hasCircle, isFalse);
  });

  test('TodayModel tolerates a day with nothing recorded', () {
    final t = TodayModel.fromJson({
      'studentId': 5,
      'fullName': 'أحمد علي',
      'dateLabel': 'الخميس 19/11/2026',
      'attendance': null,
      'sessions': [],
      'pointsToday': 0,
      'totalPoints': 150,
      'nextLesson': null,
      'week': null,
      'message': 'لم تُسجَّل جلسة اليوم بعد.',
    });
    expect(t.attendanceStatus, isNull);
    expect(t.sessions, isEmpty);
    expect(t.weekRank, isNull);
    expect(t.totalPoints, 150);
  });

  test('GradePicker marks the failing grade as a retry', () {
    expect(GradePicker.lookFor('ضعيف ويحتاج مراجعة').$3, 'يحتاج إعادة');
    expect(GradePicker.lookFor('ممتاز').$3, 'ممتاز');
  });
}
