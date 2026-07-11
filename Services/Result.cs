namespace WebApplication1.Services
{
    public class Result<T>
    {
        public bool IsSuccess { get; init; }

        public T? Data { get; init; }

        public string? ErrorMessage { get; init; }

        public ErrorCode ErrorCode { get; init; }


        public static Result<T> Success(T data)
            => new()
            {
                IsSuccess = true,
                Data = data
            };


        public static Result<T> Failure(
            ErrorCode code,
            string message)
            => new()
            {
                IsSuccess = false,
                ErrorCode = code,
                ErrorMessage = message
            };
    }

    public class Result
    {
        public bool IsSuccess { get; init; }

        public string? ErrorMessage { get; init; }

        public ErrorCode ErrorCode { get; init; }


        public static Result Success()
            => new() { IsSuccess = true };


        public static Result Failure(
            ErrorCode code,
            string message)
            => new()
            {
                IsSuccess = false,
                ErrorCode = code,
                ErrorMessage = message
            };
    }
}
