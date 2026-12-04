// v-rise: an element fades up the first time it scrolls into view (and gets the class `in`, which other
// effects such as the rolling numbers key off). One shared observer for the whole site; each element is
// dropped from it as soon as it has appeared, or when it is removed.

let observer = null;

function shared() {
  observer ??= new IntersectionObserver(
    (entries) => {
      for (const entry of entries) {
        if (!entry.isIntersecting) continue;
        entry.target.classList.add('in');
        observer.unobserve(entry.target);
      }
    },
    { rootMargin: '0px 0px -8% 0px' },
  );
  return observer;
}

export const rise = {
  mounted(el) {
    const still = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    if (still || typeof IntersectionObserver === 'undefined') {
      el.classList.add('in');
      return;
    }
    el.classList.add('rise');
    shared().observe(el);
  },
  unmounted(el) {
    observer?.unobserve(el);
  },
};
