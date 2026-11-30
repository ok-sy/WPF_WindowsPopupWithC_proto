package reference.wpf.controller;

import jakarta.servlet.FilterChain;
import jakarta.servlet.ServletException;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import org.springframework.stereotype.Component;
import org.springframework.web.filter.OncePerRequestFilter;
import java.io.IOException;

/** 실제 인증이 아닌 고정 테스트 토큰. 인증 실패는 본문 역직렬화보다 먼저 응답. */
@Component
public class ReferenceTokenFilter extends OncePerRequestFilter {
    @Override
    protected void doFilterInternal(HttpServletRequest request, HttpServletResponse response, FilterChain chain)
            throws ServletException, IOException {
        String path = request.getServletPath();
        if ("POST".equals(request.getMethod()) &&
                ("/p/api/wpf/popups".equals(path) || "/p/api/wpf/popups/results".equals(path)) &&
                !("Bearer " + ReferenceController.TOKEN).equals(request.getHeader("Authorization"))) {
            response.setStatus(HttpServletResponse.SC_UNAUTHORIZED);
            return;
        }
        chain.doFilter(request, response);
    }
}
