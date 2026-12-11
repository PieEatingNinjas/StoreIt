const translations = {
  en: {
    language: "Language",
    description: "Keep your loyalty cards, memberships and codes on your device. StoreIt is free, with no account, cloud or ads.",
    title: "StoreIt, your cards. Your codes. Your device.",
    backToTop: "StoreIt, back to top",
    navigation: "Main navigation",
    featuresNav: "Features",
    heroEyebrow: "Your cards, ready when you are",
    heroTitle: "Your cards.<br>Your codes.<br><span>Your device.</span>",
    heroCopy: "Keep your loyalty cards, memberships and personal codes together on your device. <strong>Private by design: no account, no cloud, no ads.</strong>",
    googlePlay: "Download StoreIt on Google Play",
    appStore: "Download StoreIt on the App Store",
    promise: "The StoreIt promise",
    free: "Free",
    noAds: "No ads",
    yourData: "Your data stays yours",
    featuresEyebrow: "Less searching, more time",
    featuresTitle: "Your cards, ready<br>when you are.",
    featuresCopy: "StoreIt keeps it simple: organize your cards and codes and find them as soon as you need them.",
    cardsTitle: "Cards and codes, all together",
    cardsCopy: "Scan a barcode or add your card details yourself. Store membership numbers and codes without a barcode, too.",
    favoritesTitle: "Find your favorites fast",
    favoritesCopy: "Favorite the cards you use most and add colors to keep them easy to spot. When it's time to scan, your card is ready.",
    privateTitle: "Lock away sensitive cards",
    privateCopy: "Lock sensitive cards separately. Open them with Face ID, Touch ID or your device's biometric security.",
    simpleTitle: "No hassle",
    simpleCopy: "No account needed, no ads in the way. Just open your cards when you need them.",
    sharingTitle: "Share a copy, simply",
    sharingCopy: "Share a card or code via a link. The recipient saves their own copy in StoreIt. It's a one-time share: future changes aren't synced.",
    freeTitle: "Free, really free",
    freeCopy: "StoreIt is free to use. Enjoying the app? You can",
    coffeeLink: "buy the creator a virtual coffee",
    privacyEyebrow: "Private by design",
    privacyTitle: "Your things stay yours.",
    privacyCopy: "Your cards and codes stay on your device unless you choose to share one. StoreIt doesn't need an account or send your data to a backend. No ads or ad tracking.",
    privacyDevice: "On your device, unless you share",
    privacyCloud: "No account or cloud needed",
    privacyBiometric: "Private items protected by biometric security",
    privacyAds: "No ads, no advertising tracking",
    policyTitle: "Privacy policy",
    policyDescription: "StoreIt's privacy policy.",
    policyIntro: 'This privacy policy applies to the StoreIt app (the "Application") for mobile devices, created by Bull-IT Consultancy (the "Service Provider") as a free service. This service is intended for use "AS IS".',
    policyInformationTitle: "What information does the Application obtain and how is it used?",
    policyInformation: "The Application does not collect information when you download or use it. Registration is not required to use the Application.",
    policyLocationTitle: "Does the Application collect precise real-time location information?",
    policyLocation: "The Application does not collect precise information about the location of your mobile device.",
    policyThirdPartiesTitle: "Do third parties see or have access to information obtained by the Application?",
    policyThirdParties: "The Service Provider does not collect or share your card data with third parties. If you choose to share a card or code via a link, the recipient and the services you use to send the link can access its contents.",
    policyOptOutTitle: "What are my opt-out rights?",
    policyOptOut: "You can stop using the Application by uninstalling it using the standard uninstall processes on your mobile device or through the mobile application marketplace or network.",
    policyChildrenTitle: "Children",
    policyChildrenFirst: "The Application is not used to knowingly solicit data from or market to children under the age of 13.",
    policyChildrenSecond: "The Service Provider does not knowingly collect personally identifiable information from children. The Service Provider encourages children never to submit personally identifiable information through the Application and/or Services. Parents and legal guardians are encouraged to monitor their children's internet use and help enforce this policy by instructing children never to provide personally identifiable information through the Application and/or Services without their permission.",
    policyChildrenThird: "If you have reason to believe that a child has provided personally identifiable information to the Service Provider through the Application and/or Services, please contact the Service Provider so that the necessary steps can be taken. You must also be at least 16 years old to consent to the processing of your personally identifiable information in your country (in some countries, a parent or guardian may consent on your behalf).",
    policySecurityTitle: "Security",
    policySecurity: "The Service Provider is concerned about protecting the confidentiality of your information. Although the Application does not collect your card data, information stored on your device or shared through a link may still be accessed by others. Protect your device and share links only with people you trust.",
    policyChangesTitle: "Changes",
    policyChanges: "This privacy policy may be updated from time to time for any reason. The Service Provider will notify you of changes by updating this page with the new privacy policy. You are advised to consult this policy regularly, as continued use is considered approval of changes.",
    policyDate: "The original privacy policy took effect on 23 June 2025.",
    policyConsentTitle: "Your consent",
    policyConsent: "By using the Application, you consent to the processing of your information as described in this privacy policy now and as amended by the Service Provider.",
    policyContactTitle: "Contact",
    policyContact: "If you have questions about privacy while using the Application or about its practices, contact the Service Provider by email at",
    supportTitle: "A fan of StoreIt?",
    supportCopy: "The app is free and will remain ad-free. Find StoreIt useful? Buy me a virtual coffee to help me continue developing the app. Thank you! ☕",
    buyCoffee: "Buy a coffee",
    tagline: "Your cards. Your codes. Your device.",
    homepage: "StoreIt homepage",
    shareDescription: "Open a shared card or code with StoreIt.",
    sharePageTitle: "Shared via StoreIt",
    shareImageAlt: "Sharing a card via StoreIt",
    shareTitleBefore: "Someone shared",
    shareSomething: "something",
    shareTitleAfter: "with you.",
    shareStatus: "It looks like you haven't installed StoreIt yet. StoreIt keeps your cards and codes free and private on your device.",
    shareHintTitle: "Already installed StoreIt?",
    shareHint: "Open the original link again from the message to receive the card or code. If that doesn't work, refresh this page and try the link again.",
    moreAbout: "More about StoreIt",
    card: "a card",
    code: "a code",
    cards: "cards",
    codes: "codes",
    cardsAndCodes: "cards and codes",
    invalidTitle: "This link could not be read.",
    invalidStatus: "Ask the sender to share the card or code again."
  },
  nl: {
    card: "een kaart",
    code: "een code",
    cards: "kaarten",
    codes: "codes",
    cardsAndCodes: "kaarten en codes",
    invalidTitle: "Deze link kon niet worden gelezen.",
    invalidStatus: "Vraag de afzender om de kaart of code opnieuw te delen."
  }
};

const requestedLanguage = new URLSearchParams(location.search).get("lang")?.toLowerCase().split("-")[0];
const language = requestedLanguage === "en" ? "en" : "nl";
const StoreItI18n = translations[language];
document.documentElement.lang = language;

if (language === "en") {
  document.querySelectorAll("[data-i18n]").forEach(element => {
    const text = StoreItI18n[element.dataset.i18n];
    if (element.dataset.i18nAttr) element.setAttribute(element.dataset.i18nAttr, text);
    else if (element.hasAttribute("data-i18n-html")) element.innerHTML = text;
    else element.textContent = text;
  });
}

document.querySelectorAll("[data-home-link]").forEach(link => {
  link.href = `/?lang=${language}`;
});

document.querySelectorAll("[data-policy-link]").forEach(link => {
  const url = new URL(link.href);
  url.searchParams.set("lang", language);
  link.href = url.href;
});

document.querySelectorAll(".language-picker").forEach(picker => {
  picker.value = language;
  picker.hidden = false;
  picker.addEventListener("change", () => {
    const url = new URL(location.href);
    url.searchParams.set("lang", picker.value);
    location.href = url.href;
  });
});
