using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Commands.WithdrawOtpCode;

/// <summary>Retire un code dont le message n'est certainement pas parti : ni gardé ni compté.</summary>
public sealed record WithdrawOtpCodeCommand(Guid CodeId) : ICommand<WithdrawOtpCodeResponse>;