using EduLedger.Domain.Utilities;
using Shouldly;

namespace EduLedger.Application.UnitTests.Domain;

public class CodeGeneratorTests
{
    [Test]
    public void GenerateNumberCode_Empty_StartsAtOne() => CodeGenerator.GenerateNumberCode(5, null).ShouldBe("00001");

    [Test]
    public void GenerateNumberCode_IncrementsAndPads() => CodeGenerator.GenerateNumberCode(3, "009").ShouldBe("010");

    [Test]
    public void GenerateNumberCode_Overflow_Throws() => Should.Throw<InvalidOperationException>(() => CodeGenerator.GenerateNumberCode(2, "99"));

    [Test]
    public void GenerateCode_WithPrefixAndLastCode_Increments() => CodeGenerator.GenerateCode("B-", 3, "B-002").ShouldBe("B-003");

    [Test]
    public void GenerateCode_NoLastCode_StartsAtOne() => CodeGenerator.GenerateCode("B-", 3, null).ShouldBe("B-001");
}

public class IdentityGeneratorTests
{
    [Test]
    public void NewSequentialGuid_ReturnsNonEmptyUniqueValues()
    {
        var a = IdentityGenerator.NewSequentialGuid();
        var b = IdentityGenerator.NewSequentialGuid();
        a.ShouldNotBe(Guid.Empty);
        b.ShouldNotBe(Guid.Empty);
        a.ShouldNotBe(b);
    }
}
