$(document).ready(function () {  
 $('.reviewsplan').slick({  
     dots: true,  
     infinite: true,  
     speed: 500,  
     autoplay: true,  
     autoplaySpeed: 4000,  
     fade: true,  
     cssEase: 'linear',  
 });  



 $(".showprograms").first().attr({  
     "aria-selected": "true",  
     "data-state": "active",  
     "tabindex": "-1"  
 });  
    let ariaid = $(".showprograms").first().attr("aria-controls");
    $(`[aria-labelledby="${ariaid}"]`).removeClass("hidden"); 
 

 function showPrograms() {  
     $(".showprograms").each(function () {  
         $(this).attr("aria-selected", "false");  
         $(this).attr("data-state", "inactive");  
         $(this).attr("tabindex", "0");  
         let clickedAriaId = $(this).attr("aria-controls");
         $(`[aria-labelledby="${clickedAriaId}"]`).addClass("hidden")
     });  
 }  

 $(".showprograms").on("click", function () {  
     showPrograms();  
     $(this).attr("aria-selected", "true");  
     $(this).attr("data-state", "active");  
     $(this).attr("tabindex", "-1");  

     let clickedAriaId = $(this).attr("aria-controls");  
     $(`[aria-labelledby="${clickedAriaId}"]`).removeClass("hidden")
 });  
});

document.addEventListener("DOMContentLoaded", function () {
    const currentPath = window.location.pathname;
    const navLinks = document.querySelectorAll("nav .nav-link");

    navLinks.forEach(link => {
        const href = link.getAttribute("href");
        link.classList.remove("nav-link-active");
        // Exact match
        if (href === currentPath) {
            link.classList.add("nav-link-active");
        }
    });
});