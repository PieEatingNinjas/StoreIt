const translations = {
  en: {
    language: "Language",
    description: "Your loyalty cards and personal codes, safe on your device. StoreIt is private, easy to use and free, without ads.",
    title: "StoreIt, your cards. Your codes. Your device.",
    backToTop: "StoreIt, back to top",
    navigation: "Main navigation",
    featuresNav: "Features",
    heroEyebrow: "Your cards, finally organized",
    heroTitle: "Your cards.<br>Your codes.<br><span>Your device.</span>",
    heroCopy: "All your loyalty cards, membership cards and personal codes together in one convenient place. <strong>Private on your device, without ads or a cloud.</strong>",
    googlePlay: "Download StoreIt on Google Play",
    appStore: "Download StoreIt on the App Store",
    promise: "The StoreIt promise",
    free: "Free",
    noAds: "No ads",
    yourData: "Your data stays yours",
    featuresEyebrow: "Less searching, more time",
    featuresTitle: "Everything you need.<br>Nothing you don't.",
    featuresCopy: "StoreIt keeps it simple: organize your cards and codes and find them as soon as you need them.",
    cardsTitle: "Cards & barcodes",
    cardsCopy: "Scan a barcode or enter your card details yourself. Store membership numbers and codes just as easily.",
    favoritesTitle: "Favorites up front",
    favoritesCopy: "Mark the cards you use often and find them quickly. Give cards a color to keep things organized.",
    privateTitle: "Private items",
    privateCopy: "Lock sensitive cards separately. Open them with Face ID, Touch ID or your device's biometric security.",
    simpleTitle: "No hassle",
    simpleCopy: "No account needed, no ads in the way. Just open your cards when you need them.",
    sharingTitle: "Easy sharing",
    sharingCopy: "Share a card or code via a link. The recipient saves their own copy in StoreIt. Your data stays local: later changes are not synchronized.",
    freeTitle: "Free, really free",
    freeCopy: "StoreIt is free to use. Enjoying the app? You can",
    coffeeLink: "buy the creator a virtual coffee",
    privacyEyebrow: "Privacy isn't an extra feature",
    privacyTitle: "Your things stay yours.",
    privacyCopy: "Your cards and codes are stored on your own device. StoreIt has no backend or cloud where your data is sent. Nobody is looking over your shoulder, and there are no ads.",
    privacyDevice: "Stored on your device",
    privacyCloud: "No account or cloud needed",
    privacyBiometric: "Private items protected by biometric security",
    privacyAds: "No ads, no advertising tracking",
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

document.querySelectorAll(".language-picker").forEach(picker => {
  picker.value = language;
  picker.hidden = false;
  picker.addEventListener("change", () => {
    const url = new URL(location.href);
    url.searchParams.set("lang", picker.value);
    location.href = url.href;
  });
});
