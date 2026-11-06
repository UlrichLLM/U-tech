using Shouldly;
using UTech.Domain.Common;

namespace UTech.Domain.Tests.Common;

public sealed class ResultTests
{
    [Fact]
    public void Success_WhenGivenValue_ExposesValue()
    {
        var result = Result<int>.Success(42);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(42);
    }

    [Fact]
    public void Failure_WhenGivenError_ExposesStableErrorCode()
    {
        var error = new Error("Stock.Insufficient", "Stock insuffisant.");
        var result = Result<int>.Failure(error);

        result.IsSuccess.ShouldBeFalse();
        result.Error.ShouldBe(error);
    }
}
