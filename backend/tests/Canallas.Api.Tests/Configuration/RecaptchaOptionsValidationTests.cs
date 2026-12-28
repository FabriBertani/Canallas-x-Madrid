using System.ComponentModel.DataAnnotations;
using Canallas.Api.Configuration;

namespace Canallas.Api.Tests.Configuration;

public class RecaptchaOptionsValidationTests
{
    [Fact]
    public void RecaptchaOptions_requires_secret_hostname_and_valid_score()
    {
        var invalid = new RecaptchaOptions
        {
            SecretKey = "",
            AllowedHostnames = [],
            MinimumScore = 1.5,
        };

        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(invalid, new ValidationContext(invalid), results, validateAllProperties: true);
        Assert.False(isValid);
        Assert.NotEmpty(results);
    }

    [Fact]
    public void RecaptchaOptions_accepts_valid_configuration()
    {
        var valid = new RecaptchaOptions
        {
            SecretKey = "server-secret",
            AllowedHostnames = ["localhost", "canallasxmadrid.com"],
            MinimumScore = 0.5,
        };

        var results = new List<ValidationResult>();
        Assert.True(Validator.TryValidateObject(valid, new ValidationContext(valid), results, validateAllProperties: true));
        Assert.Empty(results);
    }
}
