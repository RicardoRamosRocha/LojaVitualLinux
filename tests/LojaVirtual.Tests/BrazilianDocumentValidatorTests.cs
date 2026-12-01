using LojaVirtual.Services;
using Xunit;

namespace LojaVirtual.Tests;

public sealed class BrazilianDocumentValidatorTests
{
    [Theory]
    [InlineData("045.349.146-44")]
    [InlineData("11.222.333/0001-81")]
    public void Accepts_valid_cpf_and_cnpj(string document) => Assert.True(BrazilianDocumentValidator.IsValid(document));

    [Fact]
    public void Normalizes_without_removing_leading_zeroes()
    {
        Assert.Equal("04534914644", BrazilianDocumentValidator.Normalize("045.349.146-44"));
    }

    [Theory]
    [InlineData("111.111.111-11")]
    [InlineData("12.345.678/0001-80")]
    public void Rejects_invalid_documents(string document) => Assert.False(BrazilianDocumentValidator.IsValid(document));
}
