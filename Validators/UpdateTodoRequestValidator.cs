using FluentValidation;
using WebApplication1.Models;

namespace WebApplication1.Validators
{
    public class UpdateTodoRequestValidator : AbstractValidator<UpdateTodoRequest>
    {
        public UpdateTodoRequestValidator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("无效的ID");

            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("标题不能为空")
                .MaximumLength(200).WithMessage("标题不能超过200个字符");
        }
    }
}
