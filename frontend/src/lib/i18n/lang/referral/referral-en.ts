import type { referralFrLang } from "./referral-fr";

export const referralEnLang: Record<keyof typeof referralFrLang, string> = {
  "referral.entry.title": "Refer a friend",
  "referral.entry.offer":
    "{count, plural, one {# credit} other {# credits}} for you, {count} for your friend",
  "referral.entry.fallback": "Credits for you and for your friend",
  "referral.earned.label": "Credits earned from referrals",
  "referral.earned.value": "{count, plural, one {# credit} other {# credits}}",
  "referral.code.label": "Your code",
  "referral.code.copy": "Copy",
  "referral.code.copy.done": "Code copied.",
  "referral.code.copy.failed":
    "Copy failed. Press and hold the code to copy it.",
  "referral.rule":
    "When someone who signed up with your link tops up for the first time, you each get {count, plural, one {# credit} other {# credits}}.",
  "referral.share.whatsapp": "Share on WhatsApp",
  "referral.share.other": "Share another way",
  "referral.shareMessage":
    "Build your CV with CV IA. After your first top-up, we each get {count, plural, one {# credit} other {# credits}}. Here is my link:",
  "referral.list.title": "Your referrals",
  "referral.list.titleCount": "Your referrals ({count})",
  "referral.list.empty":
    "No one yet. Share your code with someone who is looking for a job.",
  "referral.list.latestOnly": "Only the latest {count} are shown.",
  "referral.friend.joined": "Signed up on {date}",
  "referral.friend.waiting": "Waiting for their first top-up",
  "referral.friend.rewarded":
    "{count, plural, one {# credit earned} other {# credits earned}}",
  "referral.friend.capped":
    "Topped up. No credits for you: 30-day limit reached",
};
