let isSubmitting = false; // Add a flag to prevent multiple submissions
let admissionSubmitting = false;
$("#contactForm").validator().on("submit", function (event) {
    if (event.isDefaultPrevented()) {
        // handle the invalid form...
        formError();
        submitMSG(false, "Did you fill in the form properly?");
    } else {
        // everything looks good!
        event.preventDefault();
        if (isSubmitting) return; // 🛑 Prevent multiple submissions
        if (grecaptcha.getResponse() == "") {
            formError();
            submitMSG(false, "Please complete the reCAPTCHA.");
            return; // stop form submission
        }
        isSubmitting = true; // ✅ Set the flag before submitting
        submitForm();
    }
});

function submitForm() {
    // Initiate Variables With Form Content
    var name = $("#FirstName").val();
    var lastName = $("#LastName").val();
    var email = $("#Email").val();
    var msg_subject = $("#Subject").val();
    var phone_number = $("#PhoneNumber").val();
    var message = $("#Message").val();
    var recaptach = grecaptcha.getResponse();
    const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
    if (!emailRegex.test(email)) {
        formError();
        submitMSG(false, "Invalid email format.");
        isSubmitting = false; // ⬅️ Reset flag here
        return;
    }

    var phoneRegex = /^\d{10}$/;
    if (!phoneRegex.test(phone_number)) {
        formError();
        submitMSG(false, "Please enter a valid 10-digit phone number.");
        isSubmitting = false; // ⬅️ Reset flag here
        return;
    }

    var param = {
        FirstName: name,
        LastName: lastName,
        Email: email,
        Subject: msg_subject,
        PhoneNumber: phone_number,
        Message: message,
        captach: recaptach
    };
    $.ajax({
        type: "POST",
        url: "/home/contactus",
        contentType: "application/json; charset=utf-8",
        dataType: "json",
        data: JSON.stringify(param),
        success: function (result) {
            if (result == 1) {
                formSuccess();
            } else {
                formError();
                submitMSG(false, "Please fill properly.");
                isSubmitting = false; // ⬅️ Reset here on failure
            }
        },
        error: function () {
            formError();
            submitMSG(false, "Something went wrong. Please try again.");
            isSubmitting = false; // ⬅️ Reset on AJAX error
        }
    });
}


$("#visitForm").validator().on("submit", function (event) {
    if (event.isDefaultPrevented()) {
        formError();
        submitMSG(false, "Did you fill in the form properly?");
    } else {
        event.preventDefault();
        if (grecaptcha.getResponse() == "") {
            formError();
            submitMSG(false, "Please complete the reCAPTCHA.");
            return; // stop form submission
        }
        const email = $("#Email").val().trim();
        const phone = $("#PhoneNumber").val().trim();

        const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
        const phoneRegex = /^\d{10}$/;

        if (!emailRegex.test(email)) {
            formError();
            submitMSG(false, "Invalid email format.");
            return;
        }

        if (!phoneRegex.test(phone)) {
            formError();
            submitMSG(false, "Please enter a valid 10-digit phone number.");
            return;
        }
        isSubmitting = true; // ✅ Set the flag before submitting
        this.submit();
    }
});
function formSuccess(type) {
    if (type == 0) {
        $("#customerconnect")[0].reset();
    } else {
        $("#contactForm")[0].reset();
    }

    submitMSG(true, "Message Submitted! we will reply soon.");
}
function formError() {
    $("#contactForm").removeClass().addClass('shake animated').one('webkitAnimationEnd mozAnimationEnd MSAnimationEnd oanimationend animationend', function () {
        $(this).removeClass();
    });
}
function submitMSG(valid, msg) {
    var msgClasses, title = "Success";
    $("#toast-message-css-div").removeClass();
    if (valid) {
        msgClasses = "toast-success";
    } else {
        msgClasses = "toast-error";
        title = "Error";
    }
    $("#toast-message-title").html(title);
    $("#toast-message-css-div").addClass("toast-box " + msgClasses);
    $("#msgSubmit").html(msg);
    $("#alertpopup").show();
    setTimeout(function () {
        $("#alertpopup").hide();
    }, 3000);
}


$(document).ready(function () {
    $("#admissionForm").validator().on("submit", function (event) {
        if (event.isDefaultPrevented()) {
            formError();
            submitMSG(false, "Did you fill in the form properly?");
        } else {
            if (grecaptcha.getResponse() == "") {
                event.preventDefault();
                formError();
                submitMSG(false, "Please complete the reCAPTCHA.");
                return; // stop form submission
            }

            event.preventDefault();
            let isValid = true;
            const maxPhotoSize = 2 * 1024 * 1024; // 2MB
            const maxDocSize = 5 * 1024 * 1024; // 5MB

            function setFieldError(fieldName, message) {
                const $field = $("#" + fieldName);
                const $msg = $('[data-valmsg-for="' + fieldName + '"]');
                if (message) {
                    $field.addClass("border-red-500");
                    $msg.text(message);
                } else {
                    $field.removeClass("border-red-500");
                    $msg.text("");
                }
            }

            // Validate Full Name
            const name = $("#FullName").val().trim();
            if (name === "") {
                setFieldError("FullName", "Full name is required.");
                isValid = false;
            } else {
                setFieldError("FullName", null);
            }

            // Validate Email
            const email = $("#Email").val().trim();
            const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
            if (email === "") {
                setFieldError("Email", "Email is required.");
                isValid = false;
            } else if (!emailRegex.test(email)) {
                setFieldError("Email", "Please enter a valid email address.");
                isValid = false;
            } else {
                setFieldError("Email", null);
            }

            // Validate Phone Number
            const phone = $("#PhoneNumber").val().trim();
            const phoneRegex = /^\d{10}$/;
            if (phone === "") {
                setFieldError("PhoneNumber", "Phone number is required.");
                isValid = false;
            } else if (!phoneRegex.test(phone)) {
                setFieldError("PhoneNumber", "Phone number must be exactly 10 digits.");
                isValid = false;
            } else {
                setFieldError("PhoneNumber", null);
            }

            // Validate Photo
            //const photo = $("#userPhoto")[0].files[0];
            //if (photo != undefined) {
            //    if (!photo) {
            //        $("#userPhoto").addClass("border-red-500");
            //        isValid = false;
            //    } else if (!['image/jpeg', 'image/png'].includes(photo.type)) {
            //        alert("Photo must be in JPG or PNG format.");
            //        isValid = false;
            //    } else if (photo.size > maxPhotoSize) {
            //        alert("Photo size must be less than 2MB.");
            //        isValid = false;
            //    } else {
            //        $("#Photo").removeClass("border-red-500");
            //    }
            //}


            // Validate Documents
            //const documents = $("#Documents")[0].files;
            //if (documents != undefined && documents.length != 0) {
            //    if (!documents || documents.length === 0) {
            //        $("#Documents").addClass("border-red-500");
            //        isValid = false;
            //    } else {
            //        for (let i = 0; i < documents.length; i++) {
            //            const doc = documents[i];
            //            if (!['application/pdf', 'application/msword', 'application/vnd.openxmlformats-officedocument.wordprocessingml.document'].includes(doc.type)) {
            //                alert("Documents must be in PDF, DOC, or DOCX format.");
            //                isValid = false;
            //                break;
            //            }
            //            if (doc.size > maxDocSize) {
            //                alert("Each document must be less than 5MB.");
            //                isValid = false;
            //                break;
            //            }
            //        }
            //        if (isValid) {
            //            $("#Documents").removeClass("border-red-500");
            //        }
            //    }

            if (isValid) {
                if (admissionSubmitting) {
                    return;
                }

                admissionSubmitting = true;
                const btn = document.getElementById("btnSubmit");

                btn.disabled = true;
                btn.classList.add("opacity-70", "cursor-not-allowed");

                btn.innerHTML = `
<svg class="animate-spin h-4 w-4 mr-2 inline-block"
     xmlns="http://www.w3.org/2000/svg"
     fill="none"
     viewBox="0 0 24 24">
    <circle class="opacity-25"
            cx="12"
            cy="12"
            r="10"
            stroke="currentColor"
            stroke-width="4"></circle>
    <path class="opacity-75"
          fill="currentColor"
          d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z">
    </path>
</svg>
Submitting...
`;

                const form = this;

                requestAnimationFrame(() => {
                    requestAnimationFrame(() => {
                        form.submit();
                    });
                });
            }
        }
    });

// Remove error class/inline message when user starts typing/selecting
$("input, select").on("input change", function () {
    $(this).removeClass("border-red-500");
    var fieldName = this.id;
    if (fieldName) {
        $('[data-valmsg-for="' + fieldName + '"]').text("");
    }
});
});


function runWhenDomReady(fn) {
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', fn);
    } else {
        fn();
    }
}

runWhenDomReady(function () {
    const menuButton = document.querySelector('button[aria-label="Toggle menu"]');
    const closeButton = document.getElementById('closeMobileMenu');
    const mobileMenu = document.getElementById('mobileMenu');

    if (!menuButton || !mobileMenu) return;

    menuButton.addEventListener('click', function () {
        mobileMenu.classList.remove('translate-x-full');
        mobileMenu.classList.add('translate-x-0');
        document.body.classList.add('overflow-hidden');
    });

    if (closeButton) {
        closeButton.addEventListener('click', function () {
            mobileMenu.classList.add('translate-x-full');
            mobileMenu.classList.remove('translate-x-0');
            document.body.classList.remove('overflow-hidden');
        });
    }

    // Close on nav link click
    mobileMenu.querySelectorAll('a').forEach(link => {
        link.addEventListener('click', function () {
            mobileMenu.classList.add('translate-x-full');
            mobileMenu.classList.remove('translate-x-0');
            document.body.classList.remove('overflow-hidden');
        });
    });

    // Toggle mobile dropdown panels (e.g. Programs) without closing the menu
    mobileMenu.querySelectorAll('.mobile-dropdown-toggle').forEach(toggle => {
        toggle.addEventListener('click', function () {
            const targetId = this.getAttribute('data-target');
            const panel = document.getElementById(targetId);
            if (!panel) return;
            const chevron = this.querySelector('.mobile-dropdown-chevron');
            panel.classList.toggle('hidden');
            if (chevron) {
                chevron.classList.toggle('rotate-180');
            }
        });
    });
});

runWhenDomReady(function () {
    const buttons = document.querySelectorAll(".showprograms");

    buttons.forEach(button => {
        button.addEventListener("click", function () {
            buttons.forEach(btn => btn.classList.remove("active"));
            this.classList.add("active");
        });
    });

    if (buttons.length) {
        buttons[0].classList.add("active");
    }
});