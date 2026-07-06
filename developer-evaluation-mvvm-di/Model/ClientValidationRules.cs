using System.Text.RegularExpressions;

namespace developer_evaluation_mvvm_di.Model
{
    public static class ClientValidationRules
    {
        public const string NamePattern = @"^[A-Za-zÀ-ÿ\s]+$";
        public const string NameRequiredMessage = "Name is mandatory";
        public const string LastNameRequiredMessage = "LastName is mandatory";
        public const string AddressRequiredMessage = "Address is mandatory";
        public const string NameInvalidMessage = "Name cannot contain numbers or special characters";
        public const string LastNameInvalidMessage = "LastName cannot contain numbers or special characters";
        public const string AgeRequiredMessage = "Age is mandatory";
        public const string AgeRangeMessage = "Age must be between 1 and 100";
        public const int MinAge = 1;
        public const int MaxAge = 100;

        private static readonly Regex NameRegex = new(NamePattern, RegexOptions.Compiled);

        public static bool IsValidName(string value)
        {
            return NameRegex.IsMatch(value);
        }

        public static bool IsValidAge(int age)
        {
            return age >= MinAge && age <= MaxAge;
        }
    }
}
