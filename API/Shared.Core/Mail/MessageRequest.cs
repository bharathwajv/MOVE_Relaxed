public class MessageRequest
{
    public MessageRequest(string phoneNumber, string? otpCode = null)
    {
        PhoneNumber = phoneNumber;
        OtpCode = otpCode;
    }

    public string PhoneNumber { get; set; } = string.Empty;
    public string? OtpCode { get; set; }
}