#import <Foundation/Foundation.h>
#import <HealthKit/HealthKit.h>
extern "C" void UnitySendMessage(const char *, const char *, const char *);

// HealthKit은 읽기 권한 거절 여부를 공개하지 않는다. 빈 결과를 권한 허용으로 간주하지 않는다.
static HKHealthStore *store;
static void FQReply(NSString *receiver, NSString *state, NSArray *days) {
    NSData *data=[NSJSONSerialization dataWithJSONObject:@{@"State":state,@"Days":days} options:0 error:nil];
    NSString *json=[[NSString alloc] initWithData:data encoding:NSUTF8StringEncoding];
    dispatch_async(dispatch_get_main_queue(), ^{ UnitySendMessage(receiver.UTF8String,"OnHealthResult",json.UTF8String); });
}
// 조회 구간에 기록이 없는 경우와 읽을 수 없는 항목은 전체 동기화 실패가 아니다.
// HealthKit의 빈 결과로 읽기 권한 허용/거절을 추정하지 않는다.
static BOOL FQQueryFailed(NSError *error) {
    if(!error)return NO;
    if([error.domain isEqualToString:HKErrorDomain] &&
       (error.code==HKErrorNoData||error.code==HKErrorAuthorizationDenied||error.code==HKErrorAuthorizationNotDetermined))return NO;
    // 진단 정보는 오류 분류만 남기며 건강 값·날짜·원본 기록은 기록하지 않는다.
    NSLog(@"FitQuest HealthKit query failure domain=%@ code=%ld",error.domain,(long)error.code);
    return YES;
}
// 수면 단계·공급자가 겹치는 구간은 합집합으로 계산한다. 침대에 있던 시간은 제외한다.
static double FQSleepMinutes(NSArray<HKCategorySample *> *samples, NSDate *from, NSDate *to) {
    NSMutableArray *intervals=[NSMutableArray array];
    for(HKCategorySample *sample in samples) {
        NSInteger value=sample.value;
        BOOL asleep=value==HKCategoryValueSleepAnalysisAsleep;
        if(@available(iOS 16.0,*)) asleep=asleep||value==HKCategoryValueSleepAnalysisAsleepCore||value==HKCategoryValueSleepAnalysisAsleepDeep||value==HKCategoryValueSleepAnalysisAsleepREM;
        if(!asleep)continue;
        double start=MAX(from.timeIntervalSince1970,sample.startDate.timeIntervalSince1970);
        double end=MIN(to.timeIntervalSince1970,sample.endDate.timeIntervalSince1970);
        if(end>start)[intervals addObject:@[@(start),@(end)]];
    }
    [intervals sortUsingComparator:^NSComparisonResult(NSArray *a,NSArray *b){return [a[0] compare:b[0]];}];
    double total=0,start=0,end=0;BOOL first=YES;
    for(NSArray *interval in intervals) {
        double a=[interval[0] doubleValue],b=[interval[1] doubleValue];
        if(first){start=a;end=b;first=NO;}
        else if(a<=end)end=MAX(end,b);
        else{total+=end-start;start=a;end=b;}
    }
    return (total+(first?0:end-start))/60.0;
}
static void FQQuery(NSString *receiver, int offset) {
    NSCalendar *calendar=[[NSCalendar alloc] initWithCalendarIdentifier:NSCalendarIdentifierGregorian];
    calendar.timeZone=[NSTimeZone timeZoneForSecondsFromGMT:offset*60];
    NSDate *now=[NSDate date],*today=[calendar startOfDayForDate:now];
    NSDate *start=[calendar dateByAddingUnit:NSCalendarUnitDay value:-6 toDate:today options:0];
    NSArray *identifiers=@[HKQuantityTypeIdentifierStepCount,HKQuantityTypeIdentifierDistanceWalkingRunning,HKQuantityTypeIdentifierAppleExerciseTime,HKQuantityTypeIdentifierActiveEnergyBurned];
    NSArray *keys=@[@"Steps",@"DistanceMeters",@"ExerciseMinutes",@"ActiveCalories"];
    NSArray *flags=@[@"HasData",@"HasDistance",@"HasExercise",@"HasCalories"];
    NSArray *units=@[[HKUnit countUnit],[HKUnit meterUnit],[HKUnit minuteUnit],[HKUnit kilocalorieUnit]];
    NSMutableArray *days=[NSMutableArray array];dispatch_group_t group=dispatch_group_create();__block BOOL failed=NO;
    for(NSInteger index=0;index<7;index++) {
        NSDate *from=[calendar dateByAddingUnit:NSCalendarUnitDay value:index toDate:start options:0];
        NSDate *to=index==6?now:[calendar dateByAddingUnit:NSCalendarUnitDay value:1 toDate:from options:0];
        NSDateFormatter *format=[[NSDateFormatter alloc] init];format.locale=[[NSLocale alloc] initWithLocaleIdentifier:@"en_US_POSIX"];format.timeZone=calendar.timeZone;format.dateFormat=@"yyyy-MM-dd";
        NSMutableDictionary *day=[NSMutableDictionary dictionaryWithObject:[format stringFromDate:from] forKey:@"Day"];
        [days addObject:day];
        for(NSUInteger metric=0;metric<identifiers.count;metric++) {
            HKQuantityType *type=[HKObjectType quantityTypeForIdentifier:identifiers[metric]];
            NSPredicate *predicate=[HKQuery predicateForSamplesWithStartDate:from endDate:to options:HKQueryOptionStrictStartDate];
            dispatch_group_enter(group);
            HKStatisticsQuery *query=[[HKStatisticsQuery alloc] initWithQuantityType:type quantitySamplePredicate:predicate options:HKStatisticsOptionCumulativeSum completionHandler:^(HKStatisticsQuery *q,HKStatistics *statistics,NSError *error){
                @synchronized(days) {
                    if(FQQueryFailed(error))failed=YES;
                    if(statistics.sumQuantity) {
                        double value=[statistics.sumQuantity doubleValueForUnit:units[metric]];
                        day[keys[metric]]=@(MAX(0,value));day[flags[metric]]=@YES;
                        if(metric==0)day[@"Authorized"]=@YES;
                    }
                }
                dispatch_group_leave(group);
            }];
            [store executeQuery:query];
        }
        // 날짜 경계를 가로지르는 수면은 조회한 날짜에 해당하는 구간만 잘라 합산한다.
        dispatch_group_enter(group);
        HKSampleQuery *sleep=[[HKSampleQuery alloc] initWithSampleType:[HKObjectType categoryTypeForIdentifier:HKCategoryTypeIdentifierSleepAnalysis] predicate:[HKQuery predicateForSamplesWithStartDate:from endDate:to options:HKQueryOptionNone] limit:HKObjectQueryNoLimit sortDescriptors:nil resultsHandler:^(HKSampleQuery *query,NSArray *samples,NSError *error){
            @synchronized(days) {
                if(FQQueryFailed(error))failed=YES;
                double minutes=FQSleepMinutes(samples,from,to);
                if(minutes>0){day[@"SleepMinutes"]=@(minutes);day[@"HasSleep"]=@YES;}
            }
            dispatch_group_leave(group);
        }];
        [store executeQuery:sleep];
    }
    dispatch_group_notify(group,dispatch_get_main_queue(), ^{
        NSMutableArray *available=[NSMutableArray array];
        for(NSDictionary *day in days)if(day.count>1)[available addObject:day];
        FQReply(receiver,failed?@"error":available.count?@"ready":@"empty",available);
    });
}
extern "C" void FQReadSteps(const char *receiverName,int offsetMinutes,bool requestPermission) {
    NSString *receiver=[NSString stringWithUTF8String:receiverName];
    if(![HKHealthStore isHealthDataAvailable]){FQReply(receiver,@"unavailable",@[]);return;}
    if(!store)store=[[HKHealthStore alloc] init];
    if(!requestPermission){FQQuery(receiver,offsetMinutes);return;}
    NSSet *types=[NSSet setWithObjects:
        [HKObjectType quantityTypeForIdentifier:HKQuantityTypeIdentifierStepCount],
        [HKObjectType quantityTypeForIdentifier:HKQuantityTypeIdentifierDistanceWalkingRunning],
        [HKObjectType quantityTypeForIdentifier:HKQuantityTypeIdentifierAppleExerciseTime],
        [HKObjectType quantityTypeForIdentifier:HKQuantityTypeIdentifierActiveEnergyBurned],
        [HKObjectType categoryTypeForIdentifier:HKCategoryTypeIdentifierSleepAnalysis],nil];
    [store requestAuthorizationToShareTypes:[NSSet set] readTypes:types completion:^(BOOL success,NSError *error){
        if(error||!success){FQReply(receiver,@"error",@[]);return;}
        FQQuery(receiver,offsetMinutes);
    }];
}

// 원본 건강 정보뿐 아니라 집계·보상 파일도 OS 클라우드 백업 대상에서 제외한다.
extern "C" bool FQExcludeFromBackup(const char *directory) {
    NSURL *url=[NSURL fileURLWithPath:[NSString stringWithUTF8String:directory] isDirectory:YES];
    return [url setResourceValue:@YES forKey:NSURLIsExcludedFromBackupKey error:nil];
}
