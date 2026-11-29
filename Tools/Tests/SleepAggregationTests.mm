// 합성 샘플만 사용한다. 실제 건강 저장소에는 접근하지 않는다.
#import "../../Assets/Plugins/iOS/FitQuestHealth.mm"
#include <assert.h>
extern "C" void UnitySendMessage(const char *,const char *,const char *) {}
static HKCategorySample *Sample(double start,double end,NSInteger state) {
    return [HKCategorySample categorySampleWithType:[HKObjectType categoryTypeForIdentifier:HKCategoryTypeIdentifierSleepAnalysis]
        value:state startDate:[NSDate dateWithTimeIntervalSince1970:start] endDate:[NSDate dateWithTimeIntervalSince1970:end]];
}
int main() {
    @autoreleasepool {
        NSDate *from=[NSDate dateWithTimeIntervalSince1970:1000],*to=[NSDate dateWithTimeIntervalSince1970:1600];
        assert(FQSleepMinutes(@[],from,to)==0);
        assert(FQSleepMinutes(@[Sample(900,1700,HKCategoryValueSleepAnalysisAsleepUnspecified)],from,to)==10);
        assert(FQSleepMinutes(@[Sample(1000,1400,HKCategoryValueSleepAnalysisAsleepCore),Sample(1200,1600,HKCategoryValueSleepAnalysisAsleepDeep)],from,to)==10);
        assert(FQSleepMinutes(@[Sample(1000,1600,HKCategoryValueSleepAnalysisInBed),Sample(1000,1600,HKCategoryValueSleepAnalysisAwake)],from,to)==0);
        assert(FQSleepMinutes(@[Sample(1000,1120,HKCategoryValueSleepAnalysisAsleepREM),Sample(1480,1600,HKCategoryValueSleepAnalysisAsleepUnspecified)],from,to)==4);
        assert(!FQQueryFailed(nil));
        assert(!FQQueryFailed([NSError errorWithDomain:HKErrorDomain code:HKErrorNoData userInfo:nil]));
        assert(!FQQueryFailed([NSError errorWithDomain:HKErrorDomain code:HKErrorAuthorizationDenied userInfo:nil]));
        assert(!FQQueryFailed([NSError errorWithDomain:HKErrorDomain code:HKErrorAuthorizationNotDetermined userInfo:nil]));
        assert(FQQueryFailed([NSError errorWithDomain:HKErrorDomain code:HKErrorDatabaseInaccessible userInfo:nil]));
        puts("PASS: 5 sleep aggregation and 5 query error cases (synthetic only)");
    }
}
