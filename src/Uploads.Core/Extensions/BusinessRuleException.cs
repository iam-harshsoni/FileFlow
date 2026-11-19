namespace Uploads.Core.Extensions
{
    public class BusinessRuleException : Exception
    {
        public int StatusCode { get; }

        private BusinessRuleException(string message, int statusCude) : base(message)
        {
            StatusCode = statusCude;
        }

        public static BusinessRuleException BadRequest(string message)
        {
            return new BusinessRuleException(message, 400);
        }

        public static BusinessRuleException NotFound(string message)
        {
            return new BusinessRuleException(message, 404);
        }

        public static BusinessRuleException Conflict(string message)
        {
            return new BusinessRuleException(message, 409);
        }
    }
}
