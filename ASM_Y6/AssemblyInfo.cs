using NUnit.Framework;

// Y6: các CLASS test chạy song song với nhau (test trong cùng 1 class vẫn chạy tuần tự)
[assembly: Parallelizable(ParallelScope.Fixtures)]
// Số luồng tối đa cùng lúc (ghi đè được bằng: dotnet test -- NUnit.NumberOfTestWorkers=1)
[assembly: LevelOfParallelism(4)]
