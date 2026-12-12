document.querySelectorAll("[data-password-toggle]").forEach((button) => {
    button.addEventListener("click", () => {
        const input = button.closest(".password-wrap")?.querySelector("[data-password-input]");
        if (!input) {
            return;
        }

        const showPassword = input.type === "password";
        input.type = showPassword ? "text" : "password";
        button.textContent = showPassword ? "Hide" : "Show";
        button.setAttribute("aria-label", showPassword ? "Hide password" : "Show password");
        button.setAttribute("aria-pressed", String(showPassword));
    });
});

document.querySelectorAll("[data-delete-employee]").forEach((trigger) => {
    trigger.addEventListener("click", () => {
        const modal = document.querySelector("#deleteEmployeeModal");
        if (!modal) {
            return;
        }

        modal.querySelector("[data-delete-employee-name]").textContent = trigger.dataset.employeeName;
        modal.querySelector("[data-delete-employee-id]").value = trigger.dataset.employeeId;
    });
});

document.querySelectorAll("form[data-disable-on-submit]").forEach((form) => {
    form.addEventListener("submit", () => {
        const button = form.querySelector("[data-submit-button]");
        if (!button) {
            return;
        }

        button.disabled = true;
        button.dataset.originalText = button.textContent;
        button.textContent = button.dataset.submittingText || "Saving...";
        button.setAttribute("aria-busy", "true");
    });
});
