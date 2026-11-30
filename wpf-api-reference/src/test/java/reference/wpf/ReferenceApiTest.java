package reference.wpf;
import com.fasterxml.jackson.databind.ObjectMapper;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.autoconfigure.web.servlet.AutoConfigureMockMvc;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.test.annotation.DirtiesContext;
import org.springframework.test.web.servlet.MockMvc;
import org.springframework.test.web.servlet.ResultActions;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.post;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.*;
import static org.junit.jupiter.api.Assertions.*;

@SpringBootTest
@AutoConfigureMockMvc
@DirtiesContext(classMode=DirtiesContext.ClassMode.AFTER_EACH_TEST_METHOD)
class ReferenceApiTest {
    @Autowired MockMvc mvc;
    @Autowired ObjectMapper mapper;
    @Autowired reference.wpf.service.MemoryPopupService service;
    static final String PATH="/p/api/wpf/popups", AUTH="Bearer reference-local-only";
    String query() throws Exception {
        return mvc.perform(post(PATH).header("Authorization",AUTH).contentType("application/json").content("{}"))
            .andExpect(status().isOk()).andReturn().getResponse().getContentAsString();
    }
    String request(String id) throws Exception {
        var p=mapper.readTree(query()).path("popup");
        return mapper.createObjectNode().put("resultId",id).put("deliveryId",p.path("deliveryId").asText())
            .put("popupId",p.path("popupId").asText()).put("resultType","CLOSED").toString();
    }
    ResultActions result(String body,String mode,boolean omit) throws Exception {
        return mvc.perform(post(PATH+"/results").header("Authorization",AUTH)
            .header("X-Reference-Result",mode).header("X-Reference-Omit-Code",Boolean.toString(omit))
            .contentType("application/json").content(body));
    }
    @Test void everyResponseNamesReferenceServer() throws Exception {
        mvc.perform(post("/p/api/wpf/auth/login").contentType("application/json").content("{}"))
            .andExpect(status().isOk()).andExpect(header().string("X-Reference-Server","wpf-api-reference"));
        mvc.perform(post(PATH).contentType("application/json").content("{}"))
            .andExpect(status().isUnauthorized()).andExpect(header().string("X-Reference-Server","wpf-api-reference"));
    }
    @Test void normalDuplicateAndEmpty() throws Exception {
        String body=request("r1");
        assertEquals(body,request("r1"));
        result(body,"normal",false).andExpect(status().isOk()).andExpect(jsonPath("$.resultId").value("r1"))
            .andExpect(jsonPath("$.status").value("ACCEPTED")).andExpect(jsonPath("$.nextStatus").value("AVAILABLE"))
            .andExpect(jsonPath("$.code").doesNotExist());
        result(body,"normal",false).andExpect(jsonPath("$.status").value("DUPLICATE"));
        assertEquals(1,service.receiptCount());
        result(request("r2"),"normal",false).andExpect(jsonPath("$.nextStatus").value("EMPTY"));
        assertTrue(mapper.readTree(query()).get("popup").isNull());
    }
    @Test void errorResultWithAndWithoutDelivery() throws Exception {
        var p=mapper.readTree(query()).path("popup");
        String error=mapper.createObjectNode().put("resultId","e1").put("deliveryId",p.path("deliveryId").asText())
            .put("popupId",p.path("popupId").asText()).put("resultCode",400).put("resultDesc","표시 실패").toString();
        result(error,"normal",false).andExpect(status().isOk()).andExpect(jsonPath("$.status").value("ACCEPTED"));
        result(error,"normal",false).andExpect(jsonPath("$.status").value("DUPLICATE"));
        String before=query();
        result("{\"resultId\":\"e2\",\"resultCode\":400,\"resultDesc\":\"JSON 오류\"}","normal",false)
            .andExpect(jsonPath("$.status").value("ACCEPTED"));
        assertEquals(before,query());assertEquals(2,service.receiptCount());
    }
    @ParameterizedTest
    @CsvSource({"retryable,RETRYABLE_ERROR,R5030","internal,INTERNAL_ERROR,R5000","reject-R4001,REJECTED,R4001"})
    void failureAndOptionalCode(String mode,String expected,String code) throws Exception {
        String body=request("r1");
        result(body,mode,false).andExpect(status().isOk()).andExpect(jsonPath("$.status").value(expected))
            .andExpect(jsonPath("$.code").value(code)).andExpect(jsonPath("$.nextStatus").doesNotExist());
        result(body,mode,true).andExpect(status().isOk()).andExpect(jsonPath("$.status").value(expected))
            .andExpect(jsonPath("$.code").doesNotExist()).andExpect(jsonPath("$.message").doesNotExist());
        assertEquals(0,service.receiptCount());
        result(body,"normal",false).andExpect(jsonPath("$.status").value("ACCEPTED"));
    }
    @Test void nextUnknownAfterSave() throws Exception {
        String body=request("r1");
        result(body,"next-unknown",false).andExpect(jsonPath("$.status").value("ACCEPTED"))
            .andExpect(jsonPath("$.code").value("R2001")).andExpect(jsonPath("$.nextStatus").doesNotExist());
        result(body,"next-unknown",true).andExpect(jsonPath("$.status").value("DUPLICATE"))
            .andExpect(jsonPath("$.code").doesNotExist()).andExpect(jsonPath("$.nextStatus").doesNotExist());
        assertEquals(1,service.receiptCount());
    }
    @Test void httpVersusBusinessErrors() throws Exception {
        mvc.perform(post(PATH)).andExpect(status().isUnauthorized());
        mvc.perform(post("/p/api/wpf/auth/login")).andExpect(status().isOk()).andExpect(jsonPath("$.accessToken").value("reference-local-only"));
        result("{","normal",false).andExpect(status().isBadRequest());
        result("{\"resultId\":\"r1\",\"resultCode\":200}","normal",false).andExpect(status().isOk())
            .andExpect(jsonPath("$.status").value("REJECTED")).andExpect(jsonPath("$.code").value("R4000"));
        String body=request("r2");
        result(body,"http500",false).andExpect(status().isInternalServerError());
        result(body,"http401",false).andExpect(status().isUnauthorized());
        assertEquals(0,service.receiptCount());
    }
}
