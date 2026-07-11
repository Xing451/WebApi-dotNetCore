using FluentValidation;
using WebApplication1.Models;

namespace WebApplication1.Validators
{
    public class CreateTodoRequestValidator : AbstractValidator<CreateTodoRequest>
    {
        public CreateTodoRequestValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("标题不能为空")
                .MaximumLength(200).WithMessage("标题不能超过200个字符");
        }
    }
}
