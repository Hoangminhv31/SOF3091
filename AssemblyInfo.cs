using NUnit.Framework;

// Bài 6: các CLASS test chạy song song với nhau (trong 1 class vẫn chạy lần lượt).
[assembly: Parallelizable(ParallelScope.Fixtures)]
// Tối đa 4 trình duyệt chạy cùng lúc.
[assembly: LevelOfParallelism(4)]
