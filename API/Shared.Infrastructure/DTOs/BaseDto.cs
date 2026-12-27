using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Net;
using Shared.Core;

namespace Module.Common.Core.DTOs;

public abstract class BaseDto
{
    public void Validate()
    {
        var validationContext = new ValidationContext(this);
        var validationResults = new List<ValidationResult>();
        
        if (!Validator.TryValidateObject(this, validationContext, validationResults, true))
        {
            var errors = validationResults
                .SelectMany(v => v.MemberNames.Select(m => $"{m}: {v.ErrorMessage}"))
                .ToList();
                
            throw new CustomException("Validation failed", errors, HttpStatusCode.BadRequest);
        }
    }
}