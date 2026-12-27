using Module.Auth.Core.Entities;
using Module.Common.Core.DTOs;

namespace Module.Auth.Core.DTOs
{
    namespace Module.Auth.Core.DTOs
    {
        /// <summary>
        ///     Response object for authentication operations
        /// </summary>
        public class AuthResponse
        {
            /// <summary>
            ///     Indicates whether the operation was successful
            /// </summary>
            public bool Success { get; set; }

            /// <summary>
            ///     Message describing the result of the operation
            /// </summary>
            public string Message { get; set; }

            /// <summary>
            ///     JWT token for authenticated user (null if operation failed)
            /// </summary>
            public string Token { get; set; }

            /// <summary>
            ///     ID of the user
            /// </summary>
            public int UserId { get; set; }

            public string Name { get; set; }

            /// <summary>
            ///     Mobile number of the user
            /// </summary>
            public string MobileNumber { get; set; }

            /// <summary>
            ///     Indicates whether the user account is active
            /// </summary>
            public bool IsActive { get; set; }

            /// <summary>
            ///     Role of the user in the system
            /// </summary>
            public UserRole Role { get; set; }
            public string ReferralCode { get; set; }

            public string ReferedByPrimary { get; set; }
            public string ReferedBySecondary { get; set; }
            public string ReferedByThree { get; set; }
        }
    }
}