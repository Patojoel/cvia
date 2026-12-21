using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>Le troisième code faux : le rejet est enregistré avant le refus, pour que le blocage tienne.</summary>
public sealed class PhoneNumberLockedByAttempts(int retryAfterSeconds) : PhoneNumberLocked(retryAfterSeconds), IRecordedRefusal;