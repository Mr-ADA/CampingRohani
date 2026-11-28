// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Floating header: mobile navigation toggle
const navToggle = document.querySelector("#navToggle");
const primaryNav = document.querySelector("#primaryNav");

if (navToggle && primaryNav) {
    const closeNav = () => {
        primaryNav.classList.remove("active");
        navToggle.setAttribute("aria-expanded", "false");
    };

    navToggle.addEventListener("click", () => {
        const isOpen = primaryNav.classList.toggle("active");
        navToggle.setAttribute("aria-expanded", isOpen ? "true" : "false");
    });

    // Close the menu after choosing a destination
    primaryNav.querySelectorAll("a").forEach((link) => {
        link.addEventListener("click", closeNav);
    });

    // Close the menu when clicking outside of it
    document.addEventListener("click", (e) => {
        if (!primaryNav.contains(e.target) && !navToggle.contains(e.target)) {
            closeNav();
        }
    });
}
